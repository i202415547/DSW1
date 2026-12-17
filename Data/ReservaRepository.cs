using System.Globalization;
using Microsoft.Data.SqlClient;
using TurnoLibre.Models;

namespace TurnoLibre.Data
{
    public interface IReservaRepository
    {
        List<int> HorasOcupadas(int idCancha, DateTime fecha);
        List<(DateTime Fecha, int Hora)> OcupadasSemana(int idCancha, DateTime fechaInicio);
        int Registrar(int idUsuario, List<CarritoItem> items, decimal total);
        List<ReservaResumen> ListarPorUsuario(int idUsuario);
        ReservaResumen? Obtener(int idReserva);
        List<ReservaDetalleItem> ObtenerDetalle(int idReserva);
        void Cancelar(int idReserva, int idUsuario, bool esAdmin);
        void Confirmar(int idReserva);
    }

    public class ReservaSqlRepository : IReservaRepository
    {
        private readonly ConexionSql _db;
        public ReservaSqlRepository(ConexionSql db) => _db = db;

        public static ReservaResumen MapearResumen(SqlDataReader dr) => new ReservaResumen
        {
            IdReserva = Convert.ToInt32(dr["IdReserva"]),
            CodigoReserva = dr["CodigoReserva"].ToString()!,
            IdUsuario = Convert.ToInt32(dr["IdUsuario"]),
            Cliente = dr["Cliente"].ToString()!,
            FechaRegistro = Convert.ToDateTime(dr["FechaRegistro"]),
            FechaJuego = dr["FechaJuego"] == DBNull.Value ? null : Convert.ToDateTime(dr["FechaJuego"]),
            Horas = Convert.ToInt32(dr["Horas"]),
            Total = Convert.ToDecimal(dr["Total"]),
            Estado = dr["Estado"].ToString()!
        };

        public List<int> HorasOcupadas(int idCancha, DateTime fecha)
        {
            var horas = new List<int>();
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Disponibilidad_HorasOcupadas").P("@IdCancha", idCancha).PDate("@Fecha", fecha);
            using var dr = cmd.ExecuteReader();
            while (dr.Read()) horas.Add(Convert.ToInt32(dr["HoraInicio"]));
            return horas;
        }

        public List<(DateTime Fecha, int Hora)> OcupadasSemana(int idCancha, DateTime fechaInicio)
        {
            var lista = new List<(DateTime, int)>();
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Disponibilidad_Semana").P("@IdCancha", idCancha).PDate("@FechaInicio", fechaInicio);
            using var dr = cmd.ExecuteReader();
            while (dr.Read()) lista.Add((Convert.ToDateTime(dr["Fecha"]).Date, Convert.ToInt32(dr["HoraInicio"])));
            return lista;
        }


        public int Registrar(int idUsuario, List<CarritoItem> items, decimal total)
        {
            using var cn = _db.Crear(); cn.Open();
            using var tx = cn.BeginTransaction();
            try
            {
                int idReserva;
                using (var cmd = cn.Sp("usp_Reserva_Registrar", tx).P("@IdUsuario", idUsuario).PDec("@Total", total, 10, 2))
                    idReserva = Convert.ToInt32(cmd.ExecuteScalar());

                foreach (var it in items)
                {
                    using var cmd = cn.Sp("usp_ReservaDetalle_Registrar", tx)
                        .P("@IdReserva", idReserva).P("@IdCancha", it.IdCancha)
                        .PDate("@Fecha", DateTime.ParseExact(it.Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture))
                        .P("@HoraInicio", (byte)it.Hora).PDec("@Precio", it.Precio, 8, 2);
                    cmd.ExecuteNonQuery();
                }
                tx.Commit();
                return idReserva;
            }
            catch (SqlException ex)
            {
                try { tx.Rollback(); } catch {  }
                throw SqlErrores.Traducir(ex);
            }
        }

        public List<ReservaResumen> ListarPorUsuario(int idUsuario)
        {
            var lista = new List<ReservaResumen>();
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Reserva_ListarPorUsuario").P("@IdUsuario", idUsuario);
            using var dr = cmd.ExecuteReader();
            while (dr.Read()) lista.Add(MapearResumen(dr));
            return lista;
        }

        public ReservaResumen? Obtener(int idReserva)
        {
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Reserva_Obtener").P("@IdReserva", idReserva);
            using var dr = cmd.ExecuteReader();
            return dr.Read() ? MapearResumen(dr) : null;
        }

        public List<ReservaDetalleItem> ObtenerDetalle(int idReserva)
        {
            var lista = new List<ReservaDetalleItem>();
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Reserva_ObtenerDetalle").P("@IdReserva", idReserva);
            using var dr = cmd.ExecuteReader();
            while (dr.Read())
                lista.Add(new ReservaDetalleItem
                {
                    IdDetalle = Convert.ToInt32(dr["IdDetalle"]),
                    IdCancha = Convert.ToInt32(dr["IdCancha"]),
                    Cancha = dr["Cancha"].ToString()!,
                    Fecha = Convert.ToDateTime(dr["Fecha"]),
                    HoraInicio = Convert.ToInt32(dr["HoraInicio"]),
                    Precio = Convert.ToDecimal(dr["Precio"]),
                    Activo = Convert.ToBoolean(dr["Activo"])
                });
            return lista;
        }

        public void Cancelar(int idReserva, int idUsuario, bool esAdmin)
        {
            try
            {
                using var cn = _db.Crear(); cn.Open();
                using var cmd = cn.Sp("usp_Reserva_Cancelar").P("@IdReserva", idReserva).P("@IdUsuario", idUsuario).P("@EsAdmin", esAdmin);
                cmd.ExecuteNonQuery();
            }
            catch (SqlException ex) { throw SqlErrores.Traducir(ex); }
        }

        public void Confirmar(int idReserva)
        {
            try
            {
                using var cn = _db.Crear(); cn.Open();
                using var cmd = cn.Sp("usp_Reserva_Confirmar").P("@IdReserva", idReserva);
                cmd.ExecuteNonQuery();
            }
            catch (SqlException ex) { throw SqlErrores.Traducir(ex); }
        }
    }
}
