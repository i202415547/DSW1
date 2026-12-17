using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TurnoLibre.Data;
using TurnoLibre.Models;
using TurnoLibre.Services;

namespace TurnoLibre.Controllers
{
    public class AccountController : Controller
    {
        private readonly IUsuarioRepository _usuarios;
        private readonly IBloqueoHorasService _bloqueos;
        private readonly IDisponibilidadNotificador _notificador;

        public AccountController(
            IUsuarioRepository usuarios,
            IBloqueoHorasService bloqueos,
            IDisponibilidadNotificador notificador)
        {
            _usuarios = usuarios;
            _bloqueos = bloqueos;
            _notificador = notificador;
        }

        private IActionResult IrAlInicioSegunRol(string? rol)
            => rol == Roles.Administrador
                ? RedirectToAction("Reservas", "Reportes")
                : RedirectToAction("Index", "Disponibilidad");

        [HttpGet, AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return IrAlInicioSegunRol(User.FindFirstValue(ClaimTypes.Role));
            return View(new LoginVM { ReturnUrl = returnUrl });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var usuario = _usuarios.ObtenerPorEmail(model.Email.Trim().ToLowerInvariant());
            if (usuario == null || !usuario.Activo || !PasswordHelper.Verificar(model.Password, usuario.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos, o la cuenta está desactivada.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
                new(ClaimTypes.Name, usuario.Nombre),
                new(ClaimTypes.Email, usuario.Email),
                new(ClaimTypes.Role, usuario.Rol)
            };
            var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);
            return IrAlInicioSegunRol(usuario.Rol);
        }

        [HttpGet, AllowAnonymous]
        public IActionResult Registro() => View(new RegistroVM());

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public IActionResult Registro(RegistroVM model)
        {
            if (!ModelState.IsValid) return View(model);
            try
            {
                _usuarios.Registrar(model.Nombre.Trim(), model.Email.Trim().ToLowerInvariant(),
                                    PasswordHelper.Hash(model.Password), Roles.Cliente);
                TempData["Mensaje"] = "Cuenta creada correctamente. Ya puede iniciar sesión.";
                return RedirectToAction(nameof(Login));
            }
            catch (NegocioException ex)
            {
                ModelState.AddModelError(nameof(model.Email), ex.Message);
                return View(model);
            }
        }

        [HttpPost, Authorize, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var idUsuario = User.IdUsuario();
            if (idUsuario > 0)
            {
                var liberados = _bloqueos.LiberarTodasDeUsuario(idUsuario);
                await _notificador.NotificarVariosAsync(liberados);
            }
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet, AllowAnonymous]
        public IActionResult AccessDenied() => View();
    }
}
