using Azure.Storage.Blobs;
using StitchAndShine.Web.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StitchAndShine.Web.Services
{
    public interface IMenuService
    {
        Task<List<MenuItem>> GetMenuStructureAsync();
    }

    public class MenuService : IMenuService
    {
        private readonly IConfiguration _configuration;
        private readonly BlobContainerClient _containerClient;

        public MenuService(IConfiguration configuration)
        {
            _configuration = configuration;
            var connectionString = _configuration["AzureStorage:ConnectionString"];
            var containerName = _configuration["AzureStorage:ContainerName"];
            var blobServiceClient = new BlobServiceClient(connectionString);
            _containerClient = blobServiceClient.GetBlobContainerClient(containerName);
        }

        public async Task<List<MenuItem>> GetMenuStructureAsync()
        {
            var menuItems = new Dictionary<string, MenuItem>();

            // List all blobs in the container
            await foreach (var blobItem in _containerClient.GetBlobsAsync())
            {
                var name = blobItem.Name;
                var parts = name.Split('/').Where(p => !string.IsNullOrEmpty(p)).ToList();

                if (parts.Count == 0) continue;

                // Get the top-level directory (parent menu)
                var parentName = parts[0];

                // Skip "home" directory - it's reserved for home page images
                if (parentName.Equals("home", System.StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!menuItems.ContainsKey(parentName))
                {
                    menuItems[parentName] = new MenuItem { Name = parentName };
                }

                // If there's a subdirectory (sub-menu)
                if (parts.Count >= 2)
                {
                    var subName = parts[1];
                    var existingSubMenu = menuItems[parentName].SubItems.FirstOrDefault(s => s.Name == subName);
                    
                    if (existingSubMenu == null)
                    {
                        menuItems[parentName].SubItems.Add(new MenuItem { Name = subName });
                    }
                }
            }

            return menuItems.Values.ToList();
        }
    }
}
