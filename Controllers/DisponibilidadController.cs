using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TurnoLibre.Data;
using TurnoLibre.Models;
using TurnoLibre.Services;

namespace TurnoLibre.Controllers
{
    [Authorize(Roles = Roles.Cliente + "," + Roles.Administrador)]
    public class DisponibilidadController : Controller
    {
        private static readonly string[] NombresDia = { "Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb" };

        private readonly ICanchaRepository _canchas;
        private readonly IReservaRepository _reservas;
        private readonly IBloqueoHorasService _bloqueos;
        private readonly NegocioOpciones _neg;

        public DisponibilidadController(
            ICanchaRepository canchas,
            IReservaRepository reservas,
            IBloqueoHorasService bloqueos,
            IOptions<NegocioOpciones> neg)
        {
            _canchas = canchas; _reservas = reservas; _bloqueos = bloqueos; _neg = neg.Value;
        }

        public IActionResult Index()
        {
            ViewBag.PuedeReservar = User.IsInRole(Roles.Cliente);
            ViewBag.FechaMin = HoraPeru.Hoy.ToString("yyyy-MM-dd");
            ViewBag.FechaMax = HoraPeru.Hoy.AddDays(_neg.DiasMaximosAnticipacion).ToString("yyyy-MM-dd");
            return View(_canchas.Listar(true));
        }

        private string EstadoHora(DateTime fecha, int hora, HashSet<int> ocupadas, ISet<string> enCarrito, ISet<string> retenidas, int idCancha)
        {
            var clave = $"{idCancha}|{fecha:yyyy-MM-dd}|{hora}";
            if (ocupadas.Contains(hora)) return "ocupada";
            if (fecha.Date.AddHours(hora) < HoraPeru.Ahora) return "pasada";
            if (enCarrito.Contains(clave)) return "carrito";
            if (retenidas.Contains(clave)) return "retenida";
            return "libre";
        }

        [HttpGet]
        public IActionResult Horas(int idCancha, string fecha)
        {
            if (!DateTime.TryParseExact(fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f))
                return BadRequest(new { mensaje = "La fecha no es válida." });
            var cancha = _canchas.Obtener(idCancha);
            if (cancha == null || !cancha.Activo)
                return NotFound(new { mensaje = "La cancha no está disponible." });

            var ocupadas = _reservas.HorasOcupadas(idCancha, f).ToHashSet();
            var enCarrito = HttpContext.Session.ObtenerCarrito()
                .Select(i => $"{i.IdCancha}|{i.Fecha}|{i.Hora}").ToHashSet();
            var retenidas = _bloqueos.ObtenerClavesRetenidasPorOtros(idCancha, User.IdUsuario(), f.ToString("yyyy-MM-dd"));

            var horas = new List<object>();
            for (int h = _neg.HoraApertura; h < _neg.HoraCierre; h++)
            {
                horas.Add(new
                {
                    hora = h,
                    rango = $"{h:00}:00 - {h + 1:00}:00",
                    estado = EstadoHora(f, h, ocupadas, enCarrito, retenidas, idCancha),
                    precio = Tarifa.PrecioHora(cancha, h, _neg.HoraInicioNoche),
                    noche = h >= _neg.HoraInicioNoche
                });
            }
            return Json(new
            {
                cancha = new { idCancha = cancha.IdCancha, nombre = cancha.Nombre, tipo = cancha.Tipo },
                fecha = f.ToString("yyyy-MM-dd"),
                horas
            });
        }

        [HttpGet]
        public IActionResult Semana(int idCancha, string inicio)
        {
            if (!DateTime.TryParseExact(inicio, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f))
                return BadRequest(new { mensaje = "La fecha no es válida." });
            var cancha = _canchas.Obtener(idCancha);
            if (cancha == null || !cancha.Activo)
                return NotFound(new { mensaje = "La cancha no está disponible." });

            var ocupadasSemana = _reservas.OcupadasSemana(idCancha, f);
            var enCarrito = HttpContext.Session.ObtenerCarrito()
                .Select(i => $"{i.IdCancha}|{i.Fecha}|{i.Hora}").ToHashSet();
            var retenidas = _bloqueos.ObtenerClavesRetenidasPorOtros(idCancha, User.IdUsuario());

            var dias = Enumerable.Range(0, 7).Select(n => f.AddDays(n)).ToList();
            var horas = Enumerable.Range(_neg.HoraApertura, _neg.HoraCierre - _neg.HoraApertura).ToList();

            var filas = horas.Select(h => new
            {
                hora = h,
                rango = $"{h:00}:00",
                celdas = dias.Select(d =>
                {
                    var ocup = ocupadasSemana.Where(x => x.Fecha == d.Date).Select(x => x.Hora).ToHashSet();
                    return EstadoHora(d, h, ocup, enCarrito, retenidas, idCancha);
                }).ToList()
            }).ToList();

            return Json(new
            {
                dias = dias.Select(d => new
                {
                    fecha = d.ToString("yyyy-MM-dd"),
                    etiqueta = $"{NombresDia[(int)d.DayOfWeek]} {d.ToString("dd/MM", CultureInfo.InvariantCulture)}"
                }),
                filas
            });
        }
    }
}
