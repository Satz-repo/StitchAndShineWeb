using System.Collections.Generic;

namespace StitchAndShine.Web.Models
{
    public class HomeViewModel
    {
        public List<Item> Items { get; set; } = new List<Item>();
        public List<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
        public List<Product> Products { get; set; } = new List<Product>();
    }
}
