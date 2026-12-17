using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using TurnoLibre.Hubs;

namespace TurnoLibre.Services
{
    public interface IBloqueoHorasService
    {
        bool IntentarRetener(int idCancha, string fecha, int hora, int idUsuario);
        HashSet<string> ObtenerClavesRetenidasPorOtros(int idCancha, int idUsuarioActual, string? fecha = null);
        void Liberar(int idCancha, string fecha, int hora, int idUsuario);
        List<(int IdCancha, string Fecha, int Hora)> LiberarTodasDeUsuario(int idUsuario);
        List<(int IdCancha, string Fecha, int Hora)> LimpiarExpirados();
    }

    public class BloqueoHorasService : IBloqueoHorasService
    {
        private static readonly TimeSpan DuracionRetencion = TimeSpan.FromMinutes(5);

        private sealed record BloqueoHora(int IdCancha, string Fecha, int Hora, int IdUsuario, DateTime ExpiraEnUtc);

        private readonly ConcurrentDictionary<string, BloqueoHora> _bloqueos = new();
        private readonly object _sync = new();

        private static string Clave(int idCancha, string fecha, int hora) => $"{idCancha}|{fecha}|{hora}";

        public bool IntentarRetener(int idCancha, string fecha, int hora, int idUsuario)
        {
            var ahora = DateTime.UtcNow;
            var clave = Clave(idCancha, fecha, hora);

            lock (_sync)
            {
                if (_bloqueos.TryGetValue(clave, out var actual) && actual.ExpiraEnUtc > ahora && actual.IdUsuario != idUsuario)
                    return false;

                _bloqueos[clave] = new BloqueoHora(idCancha, fecha, hora, idUsuario, ahora.Add(DuracionRetencion));
                return true;
            }
        }

        public HashSet<string> ObtenerClavesRetenidasPorOtros(int idCancha, int idUsuarioActual, string? fecha = null)
        {
            var ahora = DateTime.UtcNow;
            var resultado = new HashSet<string>();

            foreach (var kv in _bloqueos)
            {
                var b = kv.Value;
                if (b.ExpiraEnUtc <= ahora)
                {
                    _bloqueos.TryRemove(kv.Key, out _);
                    continue;
                }

                if (b.IdCancha == idCancha && b.IdUsuario != idUsuarioActual && (fecha == null || b.Fecha == fecha))
                    resultado.Add(kv.Key);
            }

            return resultado;
        }

        public void Liberar(int idCancha, string fecha, int hora, int idUsuario)
        {
            var clave = Clave(idCancha, fecha, hora);
            lock (_sync)
            {
                if (_bloqueos.TryGetValue(clave, out var actual) && actual.IdUsuario == idUsuario)
                    _bloqueos.TryRemove(clave, out _);
            }
        }

        public List<(int IdCancha, string Fecha, int Hora)> LiberarTodasDeUsuario(int idUsuario)
        {
            var liberados = new List<(int IdCancha, string Fecha, int Hora)>();
            lock (_sync)
            {
                foreach (var kv in _bloqueos)
                {
                    if (kv.Value.IdUsuario == idUsuario && _bloqueos.TryRemove(kv.Key, out var b))
                        liberados.Add((b.IdCancha, b.Fecha, b.Hora));
                }
            }
            return liberados;
        }

        public List<(int IdCancha, string Fecha, int Hora)> LimpiarExpirados()
        {
            var ahora = DateTime.UtcNow;
            var expirados = new List<(int IdCancha, string Fecha, int Hora)>();
            lock (_sync)
            {
                foreach (var kv in _bloqueos)
                {
                    if (kv.Value.ExpiraEnUtc <= ahora && _bloqueos.TryRemove(kv.Key, out var b))
                        expirados.Add((b.IdCancha, b.Fecha, b.Hora));
                }
            }
            return expirados;
        }
    }

    public interface IDisponibilidadNotificador
    {
        Task NotificarAsync(int idCancha, string? fecha = null);
        Task NotificarVariosAsync(IEnumerable<(int IdCancha, string Fecha, int Hora)> slots);
    }

    public class DisponibilidadNotificador : IDisponibilidadNotificador
    {
        private readonly IHubContext<DisponibilidadHub> _hub;
        public DisponibilidadNotificador(IHubContext<DisponibilidadHub> hub) => _hub = hub;

        public Task NotificarAsync(int idCancha, string? fecha = null)
            => _hub.Clients.All.SendAsync("DisponibilidadActualizada", new { idCancha, fecha });

        public async Task NotificarVariosAsync(IEnumerable<(int IdCancha, string Fecha, int Hora)> slots)
        {
            foreach (var grupo in slots.Select(s => (s.IdCancha, s.Fecha)).Distinct())
                await NotificarAsync(grupo.IdCancha, grupo.Fecha);
        }
    }

    public class LimpiezaBloqueosHostedService : BackgroundService
    {
        private readonly IBloqueoHorasService _bloqueos;
        private readonly IDisponibilidadNotificador _notificador;

        public LimpiezaBloqueosHostedService(IBloqueoHorasService bloqueos, IDisponibilidadNotificador notificador)
        {
            _bloqueos = bloqueos;
            _notificador = notificador;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var expirados = _bloqueos.LimpiarExpirados();
                if (expirados.Count > 0)
                    await _notificador.NotificarVariosAsync(expirados);
            }
        }
    }
}
