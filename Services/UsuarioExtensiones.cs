using System.Security.Claims;

namespace TurnoLibre.Services
{
    public static class UsuarioExtensiones
    {
        public static int IdUsuario(this ClaimsPrincipal user)
            => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
    }
}
