namespace TurnoLibre.Models
{
    public class NegocioOpciones
    {
        public int HoraApertura { get; set; } = 8;      
        public int HoraCierre { get; set; } = 23;        
        public int HoraInicioNoche { get; set; } = 18;    
        public int DiasMaximosAnticipacion { get; set; } = 30;
        public int TamanoPagina { get; set; } = 10;
    }
}
