using Microsoft.AspNetCore.Mvc;

namespace project_management_system.Controllers
{
    [Route("admin")]
    public class AdminController : Controller
    {
        [Route("login")]
        public IActionResult Login() => View();

        [Route("panel")]
        public IActionResult Panel() => View();
    }
}
