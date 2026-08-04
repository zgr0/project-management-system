using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace project_management_system.Controllers
{
    [Route("admin")]
    public class AdminController : Controller
    {
        [Route("login")]
        public IActionResult Login() => View();

        [Authorize(AuthenticationSchemes = "AdminCookie")]
        [Route("panel")]
        public IActionResult Panel() => View();

        [Route("signout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("AdminCookie");
            return Redirect("/admin/login");
        }
    }
}
