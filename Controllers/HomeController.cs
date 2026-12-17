using Microsoft.AspNetCore.Mvc;

namespace TurnoLibre.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() => View();

        public IActionResult Error() => View();
    }
}
