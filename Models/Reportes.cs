using Microsoft.AspNetCore.Mvc.Rendering;

namespace TurnoLibre.Models
{
    public class PagedResult<T>
    {
        public IReadOnlyList<T> Items { get; set; } = new List<T>();
        public int Pagina { get; set; } = 1;
        public int TamPagina { get; set; } = 10;
        public int Total { get; set; }
        public int TotalPaginas => TamPagina <= 0 ? 0 : (int)Math.Ceiling(Total / (double)TamPagina);
    }

    public class IngresoFila
    {
        public DateTime Fecha { get; set; }
        public string Cancha { get; set; } = string.Empty;
        public int Horas { get; set; }
        public decimal Ingreso { get; set; }
    }

    public class OcupacionFila
    {
        public int HoraInicio { get; set; }
        public int HorasReservadas { get; set; }
        public int HorasDisponibles { get; set; }
        public decimal PctOcupacion { get; set; }
        public string Rango => $"{HoraInicio:00}:00 - {HoraInicio + 1:00}:00";
    }

    public class FiltroReporte
    {
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public int? IdCancha { get; set; }
        public string? Estado { get; set; }
        public int Pagina { get; set; } = 1;
    }

    public class ReporteReservasVM
    {
        public FiltroReporte Filtro { get; set; } = new();
        public PagedResult<ReservaResumen> Resultado { get; set; } = new();
        public List<SelectListItem> Canchas { get; set; } = new();
    }

    public class ReporteIngresosVM
    {
        public FiltroReporte Filtro { get; set; } = new();
        public PagedResult<IngresoFila> Resultado { get; set; } = new();
        public decimal TotalIngresos { get; set; }
        public List<SelectListItem> Canchas { get; set; } = new();
    }

    public class ReporteOcupacionVM
    {
        public FiltroReporte Filtro { get; set; } = new();
        public List<OcupacionFila> Filas { get; set; } = new();
        public List<SelectListItem> Canchas { get; set; } = new();
    }

    public class PaginacionVM
    {
        public string Accion { get; set; } = string.Empty;
        public string Controlador { get; set; } = string.Empty;
        public int Pagina { get; set; }
        public int TotalPaginas { get; set; }
    }
}
