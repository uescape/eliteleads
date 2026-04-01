using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.Web.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
