using Microsoft.AspNetCore.Mvc;
using StitchAndShine.Web.Models;
using System.Collections.Generic;

namespace StitchAndShine.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            var model = new List<Item>
            {
                new Item { Id = 1, Name = "Sample Item", Description = "A demo item for the MVC scaffold." }
            };

            return View(model);
        }
    }
}
