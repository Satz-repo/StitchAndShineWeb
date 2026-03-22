using System.Collections.Generic;

namespace StitchAndShine.Web.Models
{
    public class MenuItem
    {
        public string Name { get; set; } = string.Empty;
        public List<MenuItem> SubItems { get; set; } = new List<MenuItem>();
    }
}
