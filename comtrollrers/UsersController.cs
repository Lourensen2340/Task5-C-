using Microsoft.AspNetCore.Mvc;

namespace Task5.comtrollrers
{
    public class UsersController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
