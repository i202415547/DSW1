using Microsoft.Data.SqlClient;
using TurnoLibre.Models;

namespace TurnoLibre.Data
{
    public interface ICanchaRepository
    {
        List<Cancha> Listar(bool soloActivas);
        Cancha? Obtener(int idCancha);
        int Registrar(Cancha cancha);
        void Actualizar(Cancha cancha);
        void CambiarEstado(int idCancha, bool activo);
    }

    public class CanchaSqlRepository : ICanchaRepository
    {
        private readonly ConexionSql _db;
        public CanchaSqlRepository(ConexionSql db) => _db = db;

        private static Cancha Mapear(SqlDataReader dr) => new Cancha
        {
            IdCancha = Convert.ToInt32(dr["IdCancha"]),
            Nombre = dr["Nombre"].ToString()!,
            Tipo = dr["Tipo"].ToString()!,
            PrecioDia = Convert.ToDecimal(dr["PrecioDia"]),
            PrecioNoche = Convert.ToDecimal(dr["PrecioNoche"]),
            Activo = Convert.ToBoolean(dr["Activo"])
        };

        public List<Cancha> Listar(bool soloActivas)
        {
            var lista = new List<Cancha>();
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Cancha_Listar").P("@SoloActivas", soloActivas);
            using var dr = cmd.ExecuteReader();
            while (dr.Read()) lista.Add(Mapear(dr));
            return lista;
        }

        public Cancha? Obtener(int idCancha)
        {
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Cancha_Obtener").P("@IdCancha", idCancha);
            using var dr = cmd.ExecuteReader();
            return dr.Read() ? Mapear(dr) : null;
        }

        public int Registrar(Cancha c)
        {
            try
            {
                using var cn = _db.Crear(); cn.Open();
                using var cmd = cn.Sp("usp_Cancha_Registrar")
                    .P("@Nombre", c.Nombre.Trim()).P("@Tipo", c.Tipo.Trim())
                    .PDec("@PrecioDia", c.PrecioDia, 8, 2).PDec("@PrecioNoche", c.PrecioNoche, 8, 2);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            catch (SqlException ex) { throw SqlErrores.Traducir(ex); }
        }

        public void Actualizar(Cancha c)
        {
            try
            {
                using var cn = _db.Crear(); cn.Open();
                using var cmd = cn.Sp("usp_Cancha_Actualizar")
                    .P("@IdCancha", c.IdCancha).P("@Nombre", c.Nombre.Trim()).P("@Tipo", c.Tipo.Trim())
                    .PDec("@PrecioDia", c.PrecioDia, 8, 2).PDec("@PrecioNoche", c.PrecioNoche, 8, 2);
                cmd.ExecuteNonQuery();
            }
            catch (SqlException ex) { throw SqlErrores.Traducir(ex); }
        }

        public void CambiarEstado(int idCancha, bool activo)
        {
            try
            {
                using var cn = _db.Crear(); cn.Open();
                using var cmd = cn.Sp("usp_Cancha_CambiarEstado").P("@IdCancha", idCancha).P("@Activo", activo);
                cmd.ExecuteNonQuery();
            }
            catch (SqlException ex) { throw SqlErrores.Traducir(ex); }
        }
    }
}
