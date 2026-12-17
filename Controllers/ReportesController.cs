using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using TurnoLibre.Data;
using TurnoLibre.Models;
using TurnoLibre.Services;

namespace TurnoLibre.Controllers
{
    [Authorize(Roles = Roles.Administrador)]
    public class ReportesController : Controller
    {
        private readonly IReporteRepository _reportes;
        private readonly ICanchaRepository _canchas;
        private readonly NegocioOpciones _neg;

        public ReportesController(IReporteRepository reportes, ICanchaRepository canchas, IOptions<NegocioOpciones> neg)
        {
            _reportes = reportes; _canchas = canchas; _neg = neg.Value;
        }

        private List<SelectListItem> ListaCanchas()
            => _canchas.Listar(false).Select(c => new SelectListItem(c.Nombre, c.IdCancha.ToString())).ToList();

        private static void Normalizar(FiltroReporte f)
        {
            if (f.Pagina < 1) f.Pagina = 1;
            if (f.Desde.HasValue && f.Hasta.HasValue && f.Hasta < f.Desde)
                (f.Desde, f.Hasta) = (f.Hasta, f.Desde);  
        }

        public IActionResult Reservas(FiltroReporte f)
        {
            Normalizar(f);
            return View(new ReporteReservasVM
            {
                Filtro = f,
                Resultado = _reportes.Reservas(f, _neg.TamanoPagina),
                Canchas = ListaCanchas()
            });
        }

        public IActionResult Ingresos(FiltroReporte f)
        {
            Normalizar(f);
            var (resultado, total) = _reportes.Ingresos(f, _neg.TamanoPagina);
            return View(new ReporteIngresosVM
            {
                Filtro = f,
                Resultado = resultado,
                TotalIngresos = total,
                Canchas = ListaCanchas()
            });
        }

        public IActionResult Ocupacion(FiltroReporte f)
        {
            f.Hasta ??= HoraPeru.Hoy;
            f.Desde ??= f.Hasta.Value.AddDays(-29);
            Normalizar(f);
            if ((f.Hasta.Value - f.Desde.Value).TotalDays > 366) f.Desde = f.Hasta.Value.AddDays(-366);

            return View(new ReporteOcupacionVM
            {
                Filtro = f,
                Filas = _reportes.Ocupacion(f.Desde.Value, f.Hasta.Value, f.IdCancha, _neg.HoraApertura, _neg.HoraCierre),
                Canchas = ListaCanchas()
            });
        }
    }
}
