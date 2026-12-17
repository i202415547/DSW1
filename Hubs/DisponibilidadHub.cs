using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace TurnoLibre.Hubs
{
    [Authorize]
    public class DisponibilidadHub : Hub
    {
    }
}
