using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TurnoLibre.Data;
using TurnoLibre.Models;

namespace TurnoLibre.Controllers
{
    [Authorize(Roles = Roles.Administrador)]
    public class CanchasController : Controller
    {
        private readonly ICanchaRepository _canchas;
        public CanchasController(ICanchaRepository canchas) => _canchas = canchas;

        public IActionResult Index() => View(_canchas.Listar(false));

        [HttpGet]
        public IActionResult Crear() => View("Form", new Cancha { PrecioDia = 80, PrecioNoche = 110 });

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Crear(Cancha model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                _canchas.Registrar(model);
                TempData["Mensaje"] = $"La cancha \"{model.Nombre}\" se registró correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (NegocioException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Form", model);
            }
        }

        [HttpGet]
        public IActionResult Editar(int id)
        {
            var cancha = _canchas.Obtener(id);
            if (cancha == null)
            {
                TempData["Error"] = "La cancha solicitada no existe.";
                return RedirectToAction(nameof(Index));
            }
            return View("Form", cancha);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Editar(Cancha model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                _canchas.Actualizar(model);
                TempData["Mensaje"] = $"La cancha \"{model.Nombre}\" se actualizó correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (NegocioException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Form", model);
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult CambiarEstado(int id, bool activo)
        {
            try
            {
                _canchas.CambiarEstado(id, activo);
                TempData["Mensaje"] = activo ? "La cancha fue activada." : "La cancha fue desactivada.";
            }
            catch (NegocioException ex) { TempData["Error"] = ex.Message; }
            return RedirectToAction(nameof(Index));
        }
    }
}
