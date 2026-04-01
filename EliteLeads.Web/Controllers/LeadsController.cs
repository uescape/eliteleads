using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.Web.Controllers
{
    public class LeadsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Search()
        {
            return View();
        }
        public IActionResult Active()
        {
            return View();
        }
        public IActionResult Unassigned()
        {
            return View();
        }
        public IActionResult Tasks()
        {
            return View();
        }
        public IActionResult Archive()
        {
            return View();
        }
    }
}
