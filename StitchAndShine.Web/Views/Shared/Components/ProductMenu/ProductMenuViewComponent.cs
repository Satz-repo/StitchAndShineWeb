using Microsoft.AspNetCore.Mvc;
using StitchAndShine.Web.Services;
using System.Threading.Tasks;

namespace StitchAndShine.Web.Views.Shared.Components.ProductMenu
{
    public class ProductMenuViewComponent : ViewComponent
    {
        private readonly IMenuService _menuService;

        public ProductMenuViewComponent(IMenuService menuService)
        {
            _menuService = menuService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var menuItems = await _menuService.GetMenuStructureAsync();
            return View(menuItems);
        }
    }
}
