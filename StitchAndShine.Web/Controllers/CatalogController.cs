using Microsoft.AspNetCore.Mvc;

namespace StitchAndShine.Web.Controllers
{
    public class CatalogController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        // Basic search endpoint — currently returns the Catalog Index view with the query in ViewData.
        // This is a UI convenience hook; implement real search logic later as needed.
        public IActionResult Search(string? q)
        {
            ViewData["Query"] = q;
            return View("Index");
        }

        public IActionResult Necklaces()
        {
            return View();
        }

        public IActionResult LongNecklace()
        {
            return View();
        }

        public IActionResult InvisibleChain()
        {
            return View();
        }
    }
}
