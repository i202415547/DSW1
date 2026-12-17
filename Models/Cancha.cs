using System.ComponentModel.DataAnnotations;

namespace TurnoLibre.Models
{
    public class Cancha
    {
        public int IdCancha { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(80, ErrorMessage = "Máximo 80 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El tipo de cancha es obligatorio.")]
        [StringLength(40, ErrorMessage = "Máximo 40 caracteres.")]
        public string Tipo { get; set; } = string.Empty;

        [Display(Name = "Precio por hora (día)")]
        [Range(1, 9999, ErrorMessage = "Ingrese un precio entre 1 y 9999.")]
        public decimal PrecioDia { get; set; }

        [Display(Name = "Precio por hora (noche)")]
        [Range(1, 9999, ErrorMessage = "Ingrese un precio entre 1 y 9999.")]
        public decimal PrecioNoche { get; set; }

        public bool Activo { get; set; } = true;
    }
}
