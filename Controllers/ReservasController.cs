using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TurnoLibre.Data;
using TurnoLibre.Models;
using TurnoLibre.Services;

namespace TurnoLibre.Controllers
{
    [Authorize]
    public class ReservasController : Controller
    {
        private readonly IReservaRepository _reservas;
        private readonly IDisponibilidadNotificador _notificador;

        public ReservasController(IReservaRepository reservas, IDisponibilidadNotificador notificador)
        {
            _reservas = reservas;
            _notificador = notificador;
        }

        [Authorize(Roles = Roles.Cliente)]
        public IActionResult Mis() => View(_reservas.ListarPorUsuario(User.IdUsuario()));

        public IActionResult Detalle(int id)
        {
            var reserva = _reservas.Obtener(id);
            if (reserva == null) return NotFound();
            if (!User.IsInRole(Roles.Administrador) && reserva.IdUsuario != User.IdUsuario())
                return Forbid();
            return View(new ReservaDetalleVM { Reserva = reserva, Detalles = _reservas.ObtenerDetalle(id) });
        }

        private IActionResult Volver(string? returnUrl, string accionPorDefecto, string controlador)
            => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction(accionPorDefecto, controlador);

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancelar(int id, string? returnUrl)
        {
            try
            {
                var detalles = _reservas.ObtenerDetalle(id);
                _reservas.Cancelar(id, User.IdUsuario(), User.IsInRole(Roles.Administrador));
                await _notificador.NotificarVariosAsync(
                    detalles.Select(d => (d.IdCancha, d.Fecha.ToString("yyyy-MM-dd"), (int)d.HoraInicio)));
                TempData["Mensaje"] = "La reserva fue cancelada y las horas quedaron libres.";
            }
            catch (NegocioException ex) { TempData["Error"] = ex.Message; }

            return User.IsInRole(Roles.Administrador)
                ? Volver(returnUrl, "Reservas", "Reportes")
                : Volver(returnUrl, nameof(Mis), "Reservas");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Administrador)]
        public IActionResult Confirmar(int id, string? returnUrl)
        {
            try
            {
                _reservas.Confirmar(id);
                TempData["Mensaje"] = "La reserva fue confirmada.";
            }
            catch (NegocioException ex) { TempData["Error"] = ex.Message; }
            return Volver(returnUrl, "Reservas", "Reportes");
        }
    }
}
