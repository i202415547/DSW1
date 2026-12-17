namespace TurnoLibre.Models
{
    public class Usuario
    {
        public int IdUsuario { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Rol { get; set; } = "Cliente";
        public bool Activo { get; set; } = true;
    }

    public static class Roles
    {
        public const string Cliente = "Cliente";
        public const string Administrador = "Administrador";
    }
}
