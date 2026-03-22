using Microsoft.AspNetCore.Mvc;

namespace StitchAndShine.Web.Controllers
{
    public class InfoController : Controller
    {
        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult Terms()
        {
            return View();
        }

        public IActionResult Shipping()
        {
            return View();
        }

        public IActionResult RefundDamage()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}
