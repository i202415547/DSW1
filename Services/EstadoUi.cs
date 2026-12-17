namespace TurnoLibre.Services
{
    public static class EstadoUi
    {
        public static string Clase(string estado) => estado switch
        {
            "Confirmada" => "text-bg-success",
            "Pendiente" => "text-bg-warning",
            "Cancelada" => "text-bg-secondary",
            _ => "text-bg-light"
        };
    }
}
