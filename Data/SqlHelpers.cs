using System.Data;
using Microsoft.Data.SqlClient;

namespace TurnoLibre.Data
{
    public class ConexionSql
    {
        public string Cadena { get; }
        public ConexionSql(string cadena) => Cadena = cadena;
        public SqlConnection Crear() => new SqlConnection(Cadena);
    }

    public class NegocioException : Exception
    {
        public NegocioException(string mensaje) : base(mensaje) { }
    }

    public static class SqlExtensiones
    {
        public static SqlCommand Sp(this SqlConnection cn, string nombre, SqlTransaction? tx = null)
        {
            var c = cn.CreateCommand();
            c.CommandText = nombre;
            c.CommandType = CommandType.StoredProcedure;
            c.Transaction = tx;
            return c;
        }

        public static SqlCommand P(this SqlCommand c, string nombre, object? valor)
        {
            c.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
            return c;
        }

        public static SqlCommand PDate(this SqlCommand c, string nombre, DateTime? valor)
        {
            var p = new SqlParameter(nombre, SqlDbType.Date) { Value = valor.HasValue ? valor.Value.Date : DBNull.Value };
            c.Parameters.Add(p);
            return c;
        }

        public static SqlCommand PDec(this SqlCommand c, string nombre, decimal valor, byte precision, byte escala)
        {
            c.Parameters.Add(new SqlParameter(nombre, SqlDbType.Decimal) { Precision = precision, Scale = escala, Value = valor });
            return c;
        }
    }

    public static class SqlErrores
    {
        public static NegocioException Traducir(SqlException ex)
        {
            if (ex.Number >= 50000) return new NegocioException(ex.Message);              
            if (ex.Number == 2601 || ex.Number == 2627)                             
                return new NegocioException("Una de las horas ya fue tomada por otro cliente. Actualice la disponibilidad e intente nuevamente.");
            return new NegocioException("No se pudo completar la operación en la base de datos. Intente nuevamente.");
        }
    }
}
