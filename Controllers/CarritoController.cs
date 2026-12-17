using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TurnoLibre.Data;
using TurnoLibre.Models;
using TurnoLibre.Services;

namespace TurnoLibre.Controllers
{
    [Authorize(Roles = Roles.Cliente)]
    public class CarritoController : Controller
    {
        private const int MaxHorasPorReserva = 12;

        private readonly ICanchaRepository _canchas;
        private readonly IReservaRepository _reservas;
        private readonly IBloqueoHorasService _bloqueos;
        private readonly IDisponibilidadNotificador _notificador;
        private readonly NegocioOpciones _neg;

        public CarritoController(
            ICanchaRepository canchas,
            IReservaRepository reservas,
            IBloqueoHorasService bloqueos,
            IDisponibilidadNotificador notificador,
            IOptions<NegocioOpciones> neg)
        {
            _canchas = canchas;
            _reservas = reservas;
            _bloqueos = bloqueos;
            _notificador = notificador;
            _neg = neg.Value;
        }

        public IActionResult Index()
        {
            var carrito = HttpContext.Session.ObtenerCarrito()
                .OrderBy(i => i.Fecha).ThenBy(i => i.Hora).ThenBy(i => i.NombreCancha).ToList();

            // Marca las horas que otro cliente tomó mientras estaban en el carrito
            var ocupados = new HashSet<string>();
            foreach (var g in carrito.GroupBy(i => new { i.IdCancha, i.Fecha }))
            {
                var fecha = DateTime.ParseExact(g.Key.Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                var tomadas = _reservas.HorasOcupadas(g.Key.IdCancha, fecha);
                foreach (var it in g.Where(x => tomadas.Contains(x.Hora)))
                    ocupados.Add($"{it.IdCancha}|{it.Fecha}|{it.Hora}");
            }
            return View(new CarritoVM { Items = carrito, Ocupados = ocupados });
        }

        /// <summary>Agrega una hora al carrito (llamado con fetch desde la pantalla de disponibilidad).</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Agregar([FromBody] AgregarCarritoDto dto)
        {
            if (dto == null || !DateTime.TryParseExact(dto.Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
                return BadRequest(new { ok = false, mensaje = "La fecha no es válida." });

            var hoy = HoraPeru.Hoy;
            if (fecha < hoy) return BadRequest(new { ok = false, mensaje = "No se puede reservar en una fecha pasada." });
            if (fecha > hoy.AddDays(_neg.DiasMaximosAnticipacion))
                return BadRequest(new { ok = false, mensaje = $"Solo se puede reservar hasta con {_neg.DiasMaximosAnticipacion} días de anticipación." });
            if (dto.Hora < _neg.HoraApertura || dto.Hora >= _neg.HoraCierre)
                return BadRequest(new { ok = false, mensaje = "La hora está fuera del horario de atención." });
            if (fecha.AddHours(dto.Hora) < HoraPeru.Ahora)
                return BadRequest(new { ok = false, mensaje = "Esa hora ya pasó." });

            var cancha = _canchas.Obtener(dto.IdCancha);
            if (cancha == null || !cancha.Activo)
                return NotFound(new { ok = false, mensaje = "La cancha no está disponible." });

            if (_reservas.HorasOcupadas(dto.IdCancha, fecha).Contains(dto.Hora))
                return Conflict(new { ok = false, mensaje = "Esa hora acaba de ser reservada por otro cliente." });

            var carrito = HttpContext.Session.ObtenerCarrito();
            var clave = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (carrito.Any(i => i.IdCancha == dto.IdCancha && i.Fecha == clave && i.Hora == dto.Hora))
                return Conflict(new { ok = false, mensaje = "Esa hora ya está en su carrito." });
            if (carrito.Count >= MaxHorasPorReserva)
                return BadRequest(new { ok = false, mensaje = $"Un carrito admite como máximo {MaxHorasPorReserva} horas." });

            var idUsuario = User.IdUsuario();
            if (!_bloqueos.IntentarRetener(dto.IdCancha, clave, dto.Hora, idUsuario))
                return Conflict(new { ok = false, mensaje = "Otro usuario está por confirmar esa hora en este momento." });

            carrito.Add(new CarritoItem
            {
                IdCancha = cancha.IdCancha,
                NombreCancha = cancha.Nombre,
                Fecha = clave,
                Hora = dto.Hora,
                Precio = Tarifa.PrecioHora(cancha, dto.Hora, _neg.HoraInicioNoche)
            });
            HttpContext.Session.GuardarCarrito(carrito);
            await _notificador.NotificarAsync(dto.IdCancha, clave);

            return Json(new { ok = true, mensaje = "Hora agregada al carrito.", cantidad = carrito.Count, total = carrito.Sum(i => i.Precio) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Quitar(string fecha, int idCancha, int hora)
        {
            var carrito = HttpContext.Session.ObtenerCarrito();
            carrito.RemoveAll(i => i.IdCancha == idCancha && i.Fecha == fecha && i.Hora == hora);
            HttpContext.Session.GuardarCarrito(carrito);
            _bloqueos.Liberar(idCancha, fecha, hora, User.IdUsuario());
            await _notificador.NotificarAsync(idCancha, fecha);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Vaciar()
        {
            HttpContext.Session.VaciarCarrito();
            var liberados = _bloqueos.LiberarTodasDeUsuario(User.IdUsuario());
            await _notificador.NotificarVariosAsync(liberados);
            TempData["Mensaje"] = "El carrito quedó vacío.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirmar()
        {
            var carrito = HttpContext.Session.ObtenerCarrito();
            if (carrito.Count == 0)
            {
                TempData["Error"] = "Su carrito está vacío.";
                return RedirectToAction(nameof(Index));
            }

            decimal total = 0;
            foreach (var it in carrito)
            {
                var cancha = _canchas.Obtener(it.IdCancha);
                if (cancha == null || !cancha.Activo)
                {
                    TempData["Error"] = $"La cancha \"{it.NombreCancha}\" ya no está disponible. Quite esas horas del carrito.";
                    return RedirectToAction(nameof(Index));
                }
                it.Precio = Tarifa.PrecioHora(cancha, it.Hora, _neg.HoraInicioNoche);
                total += it.Precio;
            }

            try
            {
                int idReserva = _reservas.Registrar(User.IdUsuario(), carrito, total);
                HttpContext.Session.VaciarCarrito();
                var liberados = _bloqueos.LiberarTodasDeUsuario(User.IdUsuario());
                await _notificador.NotificarVariosAsync(liberados);
                TempData["Mensaje"] = "¡Reserva registrada! Queda en estado Pendiente hasta que el local la confirme.";
                return RedirectToAction("Detalle", "Reservas", new { id = idReserva });
            }
            catch (NegocioException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
