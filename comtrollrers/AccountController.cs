using Microsoft.AspNetCore.Mvc;

namespace Task5.comtrollrers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
