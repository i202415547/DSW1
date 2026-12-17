using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TurnoLibre.Data;
using TurnoLibre.Models;
using TurnoLibre.Services;

namespace TurnoLibre.Controllers
{
    [Authorize(Roles = Roles.Administrador)]
    public class UsuariosController : Controller
    {
        private readonly IUsuarioRepository _usuarios;
        public UsuariosController(IUsuarioRepository usuarios) => _usuarios = usuarios;

        public IActionResult Index(string? buscar)
        {
            ViewBag.Buscar = buscar;
            return View(_usuarios.Listar(buscar));
        }

        [HttpGet]
        public IActionResult Crear() => View("Form", new UsuarioFormVM());

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Crear(UsuarioFormVM model)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), "La contraseña es obligatoria para un usuario nuevo.");
            if (!ModelState.IsValid) return View("Form", model);

            try
            {
                var id = _usuarios.Registrar(model.Nombre.Trim(), model.Email.Trim().ToLowerInvariant(),
                                             PasswordHelper.Hash(model.Password!), model.Rol);
                if (!model.Activo)  
                {
                    var u = _usuarios.Obtener(id)!;
                    u.Activo = false;
                    _usuarios.Actualizar(u, null);
                }
                TempData["Mensaje"] = $"El usuario \"{model.Nombre}\" se registró correctamente.";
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
            var u = _usuarios.Obtener(id);
            if (u == null)
            {
                TempData["Error"] = "El usuario solicitado no existe.";
                return RedirectToAction(nameof(Index));
            }
            return View("Form", new UsuarioFormVM { IdUsuario = u.IdUsuario, Nombre = u.Nombre, Email = u.Email, Rol = u.Rol, Activo = u.Activo });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Editar(UsuarioFormVM model)
        {
            if (!ModelState.IsValid) return View("Form", model);
            if (model.IdUsuario == User.IdUsuario() && (!model.Activo || model.Rol != Roles.Administrador))
            {
                ModelState.AddModelError(string.Empty, "No puede quitarse a sí mismo el rol de administrador ni desactivar su propia cuenta.");
                return View("Form", model);
            }
            try
            {
                var u = new Usuario
                {
                    IdUsuario = model.IdUsuario,
                    Nombre = model.Nombre.Trim(),
                    Email = model.Email.Trim().ToLowerInvariant(),
                    Rol = model.Rol,
                    Activo = model.Activo
                };
                var nuevoHash = string.IsNullOrWhiteSpace(model.Password) ? null : PasswordHelper.Hash(model.Password);
                _usuarios.Actualizar(u, nuevoHash);
                TempData["Mensaje"] = $"El usuario \"{model.Nombre}\" se actualizó correctamente.";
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
            if (id == User.IdUsuario() && !activo)
            {
                TempData["Error"] = "No puede desactivar su propia cuenta.";
                return RedirectToAction(nameof(Index));
            }
            try
            {
                var u = _usuarios.Obtener(id);
                if (u == null) { TempData["Error"] = "El usuario no existe."; return RedirectToAction(nameof(Index)); }
                u.Activo = activo;
                _usuarios.Actualizar(u, null);
                TempData["Mensaje"] = activo ? "Usuario activado." : "Usuario desactivado.";
            }
            catch (NegocioException ex) { TempData["Error"] = ex.Message; }
            return RedirectToAction(nameof(Index));
        }
    }
}
