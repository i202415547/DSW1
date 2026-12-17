using Microsoft.Data.SqlClient;
using TurnoLibre.Models;

namespace TurnoLibre.Data
{
    public interface IUsuarioRepository
    {
        int Registrar(string nombre, string email, string passwordHash, string rol);
        Usuario? ObtenerPorEmail(string email);
        Usuario? Obtener(int idUsuario);
        List<Usuario> Listar(string? buscar);
        void Actualizar(Usuario usuario, string? nuevoPasswordHash);
    }

    public class UsuarioSqlRepository : IUsuarioRepository
    {
        private readonly ConexionSql _db;
        public UsuarioSqlRepository(ConexionSql db) => _db = db;

        private static Usuario Mapear(SqlDataReader dr) => new Usuario
        {
            IdUsuario = Convert.ToInt32(dr["IdUsuario"]),
            Nombre = dr["Nombre"].ToString()!,
            Email = dr["Email"].ToString()!,
            PasswordHash = dr["PasswordHash"].ToString()!,
            Rol = dr["Rol"].ToString()!,
            Activo = Convert.ToBoolean(dr["Activo"])
        };

        public int Registrar(string nombre, string email, string passwordHash, string rol)
        {
            try
            {
                using var cn = _db.Crear(); cn.Open();
                using var cmd = cn.Sp("usp_Usuario_Registrar")
                    .P("@Nombre", nombre).P("@Email", email).P("@PasswordHash", passwordHash).P("@Rol", rol);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            catch (SqlException ex) { throw SqlErrores.Traducir(ex); }
        }

        public Usuario? ObtenerPorEmail(string email)
        {
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Usuario_ObtenerPorEmail").P("@Email", email);
            using var dr = cmd.ExecuteReader();
            return dr.Read() ? Mapear(dr) : null;
        }

        public Usuario? Obtener(int idUsuario)
        {
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Usuario_Obtener").P("@IdUsuario", idUsuario);
            using var dr = cmd.ExecuteReader();
            return dr.Read() ? Mapear(dr) : null;
        }

        public List<Usuario> Listar(string? buscar)
        {
            var lista = new List<Usuario>();
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Usuario_Listar").P("@Buscar", string.IsNullOrWhiteSpace(buscar) ? null : buscar.Trim());
            using var dr = cmd.ExecuteReader();
            while (dr.Read()) lista.Add(Mapear(dr));
            return lista;
        }

        public void Actualizar(Usuario u, string? nuevoPasswordHash)
        {
            try
            {
                using var cn = _db.Crear(); cn.Open();
                using var cmd = cn.Sp("usp_Usuario_Actualizar")
                    .P("@IdUsuario", u.IdUsuario).P("@Nombre", u.Nombre).P("@Email", u.Email)
                    .P("@Rol", u.Rol).P("@Activo", u.Activo).P("@PasswordHash", nuevoPasswordHash);
                cmd.ExecuteNonQuery();
            }
            catch (SqlException ex) { throw SqlErrores.Traducir(ex); }
        }
    }
}
