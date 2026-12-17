using System.Data;
using Microsoft.Data.SqlClient;
using TurnoLibre.Models;

namespace TurnoLibre.Data
{
    public interface IReporteRepository
    {
        PagedResult<ReservaResumen> Reservas(FiltroReporte filtro, int tamPagina);
        (PagedResult<IngresoFila> Resultado, decimal TotalIngresos) Ingresos(FiltroReporte filtro, int tamPagina);
        List<OcupacionFila> Ocupacion(DateTime desde, DateTime hasta, int? idCancha, int horaApertura, int horaCierre);
    }

    public class ReporteSqlRepository : IReporteRepository
    {
        private readonly ConexionSql _db;
        public ReporteSqlRepository(ConexionSql db) => _db = db;

        public PagedResult<ReservaResumen> Reservas(FiltroReporte f, int tamPagina)
        {
            var items = new List<ReservaResumen>();
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Reporte_Reservas")
                .PDate("@Desde", f.Desde).PDate("@Hasta", f.Hasta)
                .P("@IdCancha", f.IdCancha)
                .P("@Estado", string.IsNullOrWhiteSpace(f.Estado) ? null : f.Estado)
                .P("@Pagina", f.Pagina).P("@TamPagina", tamPagina);
            var total = new SqlParameter("@Total", SqlDbType.Int) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(total);

            using (var dr = cmd.ExecuteReader())
                while (dr.Read()) items.Add(ReservaSqlRepository.MapearResumen(dr));

            return new PagedResult<ReservaResumen> { Items = items, Pagina = f.Pagina, TamPagina = tamPagina, Total = Convert.ToInt32(total.Value) };
        }

        public (PagedResult<IngresoFila> Resultado, decimal TotalIngresos) Ingresos(FiltroReporte f, int tamPagina)
        {
            var items = new List<IngresoFila>();
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Reporte_Ingresos")
                .PDate("@Desde", f.Desde).PDate("@Hasta", f.Hasta)
                .P("@IdCancha", f.IdCancha)
                .P("@Pagina", f.Pagina).P("@TamPagina", tamPagina);
            var total = new SqlParameter("@Total", SqlDbType.Int) { Direction = ParameterDirection.Output };
            var suma = new SqlParameter("@TotalIngresos", SqlDbType.Decimal) { Precision = 12, Scale = 2, Direction = ParameterDirection.Output };
            cmd.Parameters.Add(total);
            cmd.Parameters.Add(suma);

            using (var dr = cmd.ExecuteReader())
                while (dr.Read())
                    items.Add(new IngresoFila
                    {
                        Fecha = Convert.ToDateTime(dr["Fecha"]),
                        Cancha = dr["Cancha"].ToString()!,
                        Horas = Convert.ToInt32(dr["Horas"]),
                        Ingreso = Convert.ToDecimal(dr["Ingreso"])
                    });

            var res = new PagedResult<IngresoFila> { Items = items, Pagina = f.Pagina, TamPagina = tamPagina, Total = Convert.ToInt32(total.Value) };
            return (res, Convert.ToDecimal(suma.Value));
        }

        public List<OcupacionFila> Ocupacion(DateTime desde, DateTime hasta, int? idCancha, int horaApertura, int horaCierre)
        {
            var lista = new List<OcupacionFila>();
            using var cn = _db.Crear(); cn.Open();
            using var cmd = cn.Sp("usp_Reporte_Ocupacion")
                .PDate("@Desde", desde).PDate("@Hasta", hasta).P("@IdCancha", idCancha)
                .P("@HoraApertura", horaApertura).P("@HoraCierre", horaCierre);
            using var dr = cmd.ExecuteReader();
            while (dr.Read())
                lista.Add(new OcupacionFila
                {
                    HoraInicio = Convert.ToInt32(dr["HoraInicio"]),
                    HorasReservadas = Convert.ToInt32(dr["HorasReservadas"]),
                    HorasDisponibles = Convert.ToInt32(dr["HorasDisponibles"]),
                    PctOcupacion = Convert.ToDecimal(dr["PctOcupacion"])
                });
            return lista;
        }
    }
}
