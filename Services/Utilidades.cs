using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using TurnoLibre.Data;
using TurnoLibre.Models;

namespace TurnoLibre.Services
{

    public static class PasswordHelper
    {
        private const int Iteraciones = 100_000;
        private const int TamSalt = 16;
        private const int TamClave = 32;

        public static string Hash(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(TamSalt);
            var clave = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iteraciones, HashAlgorithmName.SHA256, TamClave);
            return $"{Iteraciones}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(clave)}";
        }

        public static bool Verificar(string password, string hashGuardado)
        {
            var partes = hashGuardado.Split('.');
            if (partes.Length != 3 || !int.TryParse(partes[0], out var iter)) return false;
            try
            {
                var salt = Convert.FromBase64String(partes[1]);
                var esperado = Convert.FromBase64String(partes[2]);
                var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iter, HashAlgorithmName.SHA256, esperado.Length);
                return CryptographicOperations.FixedTimeEquals(actual, esperado);
            }
            catch (FormatException) { return false; }
        }
    }

    public static class HoraPeru
    {
        public static DateTime Ahora => DateTime.UtcNow.AddHours(-5);
        public static DateTime Hoy => Ahora.Date;
    }

    public static class Tarifa
    {
        public static decimal PrecioHora(Cancha c, int hora, int horaInicioNoche)
            => hora >= horaInicioNoche ? c.PrecioNoche : c.PrecioDia;
    }

    public static class SesionExtensiones
    {
        private const string Clave = "carrito";

        public static List<CarritoItem> ObtenerCarrito(this ISession sesion)
        {
            var json = sesion.GetString(Clave);
            return string.IsNullOrEmpty(json)
                ? new List<CarritoItem>()
                : JsonSerializer.Deserialize<List<CarritoItem>>(json) ?? new List<CarritoItem>();
        }

        public static void GuardarCarrito(this ISession sesion, List<CarritoItem> carrito)
            => sesion.SetString(Clave, JsonSerializer.Serialize(carrito));

        public static void VaciarCarrito(this ISession sesion) => sesion.Remove(Clave);
    }

    public static class DbSeeder
    {
        public static void Inicializar(IUsuarioRepository repo)
        {
            Crear(repo, "Administrador Turno Libre", "admin@turnolibre.pe", "Admin123!", Roles.Administrador);
            Crear(repo, "Cliente de Prueba", "cliente@turnolibre.pe", "Cliente123!", Roles.Cliente);
        }

        private static void Crear(IUsuarioRepository repo, string nombre, string email, string password, string rol)
        {
            if (repo.ObtenerPorEmail(email) == null)
                repo.Registrar(nombre, email, PasswordHelper.Hash(password), rol);
        }
    }
}
