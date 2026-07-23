using Microsoft.AspNetCore.Mvc;
using project_management_system.Models;
using System.Diagnostics;

namespace project_management_system.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Auth()
        {
            return View();
        }

        public IActionResult Projects()
        {
            return View();
        }

        public IActionResult Tasks()
        {
            return View();
        }

        public IActionResult TaskDetail(int id)
        {
            ViewData["TaskId"] = id;
            return View();
        }

        public IActionResult ProjectDetail(int id)
        {
            ViewData["ProjectId"] = id;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
