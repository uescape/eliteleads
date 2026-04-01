using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.Web.Controllers
{
    public class UserController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Profile()
        {
            return View();
        }
    }
}
