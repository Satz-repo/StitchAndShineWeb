using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Mvc;
using StitchAndShine.Web.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;
using System.IO;

namespace StitchAndShine.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;

        public HomeController(IConfiguration configuration, IWebHostEnvironment environment)
        {
            _configuration = configuration;
            _environment = environment;
        }

        public async Task<IActionResult> DebugHome()
        {
            var connectionString = _configuration.GetValue<string>("AzureStorage:ConnectionString");
            var containerName = _configuration.GetValue<string>("AzureStorage:ContainerName");
            var blobContainerClient = new BlobContainerClient(connectionString, containerName);

            var blobList = new List<string>();
            var homeBlobs = new List<string>();
            
            // List all blobs
            await foreach (var blob in blobContainerClient.GetBlobsAsync())
            {
                blobList.Add(blob.Name);
                if (blob.Name.StartsWith("home", System.StringComparison.OrdinalIgnoreCase))
                {
                    homeBlobs.Add(blob.Name);
                }
            }

            var output = $"Total blobs in container: {blobList.Count}\n\n";
            output += $"Blobs starting with 'home':\n";
            if (homeBlobs.Count > 0)
            {
                output += string.Join("\n", homeBlobs);
            }
            else
            {
                output += "NO HOME BLOBS FOUND!\n\n";
                output += "All blobs in container:\n" + string.Join("\n", blobList.Take(20));
            }

            return Content(output, "text/plain");
        
            var products = await LoadProductsFromAzure();
            
            // DEBUG: If no products found, use hardcoded data
            if (products.Count == 0)
            {
                products = new List<Product>
                {
                    new Product { Name = "Product 1", Title = "Temple Collection - 1", Price = 100, Description = "Temple Collection for beautiful day", ImageUrl = "https://via.placeholder.com/320x240.png?text=Product+1" },
                    new Product { Name = "Product 2", Title = "Temple Collection - 2", Price = 100, Description = "Temple Collection for beautiful day", ImageUrl = "https://via.placeholder.com/320x240.png?text=Product+2" },
                    new Product { Name = "Product 3", Title = "Temple Collection - 3", Price = 100, Description = "Temple Collection for beautiful day", ImageUrl = "https://via.placeholder.com/320x240.png?text=Product+3" },
                    new Product { Name = "Product 4", Title = "Temple Collection - 4", Price = 100, Description = "Temple Collection for beautiful day", ImageUrl = "https://via.placeholder.com/320x240.png?text=Product+4" }
                };
                System.Diagnostics.Debug.WriteLine("WARNING: No products found in Azure, using hardcoded placeholders");
            }

            var model = new HomeViewModel
            {
                Items = new List<Item>
                {
                    new Item { Id = 1, Name = "Sample Item", Description = "A demo item for the MVC scaffold." }
                },
                Products = products
            };

            return View(model);
        }

        private async Task<List<Product>> LoadProductsFromAzure()
        {
            var products = new List<Product>();

            try
            {
                var connectionString = _configuration.GetValue<string>("AzureStorage:ConnectionString");
                var containerName = _configuration.GetValue<string>("AzureStorage:ContainerName");

                var blobContainerClient = new BlobContainerClient(connectionString, containerName);

                // Load product details from JSON
                var productDetails = LoadProductDetails();

                int productIndex = 1;
                // List all blobs in the container and filter for home directory
                await foreach (var blobItem in blobContainerClient.GetBlobsAsync())
                {
                    var blobName = blobItem.Name;
                    
                    // Skip directory entries
                    if (blobName.EndsWith("/")) continue;
                    
                    // Only include blobs from the "home" folder
                    if (!blobName.StartsWith("home/", System.StringComparison.OrdinalIgnoreCase) && 
                        !blobName.StartsWith("home", System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    
                    // Get only image files
                    var extension = System.IO.Path.GetExtension(blobName).ToLower();
                    if (!new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }.Contains(extension))
                        continue;
                    
                    var fileName = System.IO.Path.GetFileNameWithoutExtension(blobName);
                    
                    var product = new Product
                    {
                        BlobName = blobName,
                        Name = fileName,
                        ImageUrl = blobContainerClient.Uri.AbsoluteUri.TrimEnd('/') + "/" + blobName,
                        Title = fileName,
                        Price = 999,
                        Description = "Product description"
                    };

                    // Try to find matching product details from JSON
                    if (productDetails.TryGetValue("Home", out var homeProducts) && homeProducts is JsonElement homeArray)
                    {
                        var matchingProduct = FindProductByIndex(homeArray, productIndex);
                        if (matchingProduct.HasValue)
                        {
                            try
                            {
                                product.Title = matchingProduct.Value.GetProperty("Tittle").GetString() ?? fileName;
                                product.Price = matchingProduct.Value.GetProperty("Price").GetDecimal();
                                product.Description = matchingProduct.Value.GetProperty("Desc").GetString() ?? "Product description";
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"Error reading product details: {ex.Message}");
                            }
                        }
                    }

                    products.Add(product);
                    productIndex++;

                    if (products.Count >= 4)
                        break;
                }

                System.Diagnostics.Debug.WriteLine($"Loaded {products.Count} products from Azure for Home");
                return products;
            }
            catch (Exception ex)
            {
                // Log error and return empty list
                System.Diagnostics.Debug.WriteLine($"Error loading products from Azure: {ex.Message}");
            }

            return products;
        }

        private Dictionary<string, JsonElement> LoadProductDetails()
        {
            var result = new Dictionary<string, JsonElement>();

            try
            {
                var jsonPath = System.IO.Path.Combine(_environment.ContentRootPath, "ProdcutDetails.json");
                if (System.IO.File.Exists(jsonPath))
                {
                    var json = System.IO.File.ReadAllText(jsonPath);
                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        foreach (var property in doc.RootElement.EnumerateObject())
                        {
                            result[property.Name] = property.Value.Clone();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading product details: {ex.Message}");
            }

            return result;
        }

        private JsonElement? FindProductByIndex(JsonElement array, int index)
        {
            try
            {
                int count = 0;
                foreach (var item in array.EnumerateArray())
                {
                    count++;
                    if (item.TryGetProperty("Id", out var idElement) && idElement.GetInt32() == index)
                    {
                        return item;
                    }
                }
            }
            catch { }

            return null;
        }
    }
}
