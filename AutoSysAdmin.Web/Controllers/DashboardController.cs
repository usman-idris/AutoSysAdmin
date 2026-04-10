using Microsoft.AspNetCore.Mvc;

namespace AutoSysAdmin.Web.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index() => View();
    }
}