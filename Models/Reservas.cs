using System.Globalization;
using System.Text.Json.Serialization;

namespace TurnoLibre.Models
{
    public class ReservaResumen
    {
        public int IdReserva { get; set; }
        public string CodigoReserva { get; set; } = string.Empty;
        public int IdUsuario { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaJuego { get; set; }
        public int Horas { get; set; }
        public decimal Total { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public class ReservaDetalleItem
    {
        public int IdDetalle { get; set; }
        public int IdCancha { get; set; }
        public string Cancha { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public int HoraInicio { get; set; }
        public decimal Precio { get; set; }
        public bool Activo { get; set; }
        public string Rango => $"{HoraInicio:00}:00 - {HoraInicio + 1:00}:00";
    }

    public class CarritoItem
    {
        public int IdCancha { get; set; }
        public string NombreCancha { get; set; } = string.Empty;
        public string Fecha { get; set; } = string.Empty;   
        public int Hora { get; set; }
        public decimal Precio { get; set; }

        [JsonIgnore] public string Rango => $"{Hora:00}:00 - {Hora + 1:00}:00";

        [JsonIgnore]
        public string FechaTexto => DateTime.TryParseExact(Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : Fecha;
    }

    public class AgregarCarritoDto
    {
        public int IdCancha { get; set; }
        public string Fecha { get; set; } = string.Empty;
        public int Hora { get; set; }
    }
}

namespace TurnoLibre.Models
{
    public class ReservaDetalleVM
    {
        public ReservaResumen Reserva { get; set; } = new();
        public List<ReservaDetalleItem> Detalles { get; set; } = new();
    }

    public class CarritoVM
    {
        public List<CarritoItem> Items { get; set; } = new();
        public HashSet<string> Ocupados { get; set; } = new();  
        public decimal Total => Items.Sum(i => i.Precio);
    }
}
