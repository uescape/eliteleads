using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.Web.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Agency()
        {
            return View();
        }
        public IActionResult Leads()
        {
            return View();
        }
        public IActionResult Velocity()
        {
            return View();
        }
        public IActionResult Reports()
        {
            return View();
        }
    }
}
