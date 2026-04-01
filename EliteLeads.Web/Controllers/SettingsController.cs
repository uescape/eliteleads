using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.Web.Controllers
{
    public class SettingsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
