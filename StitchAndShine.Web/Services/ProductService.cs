using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using StitchAndShine.Web.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Text.Json;
using System.IO;

namespace StitchAndShine.Web.Services
{
    public interface IProductService
    {
        Task<List<Product>> GetProductsByCollectionAsync(string collection, string subcollection);
    }

    public class ProductService : IProductService
    {
        private readonly IConfiguration _configuration;
        private readonly BlobContainerClient _containerClient;
        private readonly IWebHostEnvironment _environment;

        public ProductService(IConfiguration configuration, IWebHostEnvironment environment)
        {
            _configuration = configuration;
            _environment = environment;
            var connectionString = _configuration["AzureStorage:ConnectionString"];
            var containerName = _configuration["AzureStorage:ContainerName"];
            var blobServiceClient = new BlobServiceClient(connectionString);
            _containerClient = blobServiceClient.GetBlobContainerClient(containerName);
        }

        public async Task<List<Product>> GetProductsByCollectionAsync(string collection, string subcollection)
        {
            var products = new List<Product>();

            // Build the prefix: e.g., "Neck Lace/Invisible Chain/"
            // Don't use Uri.EscapeDataString - just use the raw names with forward slash
            var prefix = $"{collection}/{subcollection}/";

            // Load product details from JSON
            var productDetails = LoadProductDetails();

            int productIndex = 1;
            
            // List all blobs with this prefix
            await foreach (var blobItem in _containerClient.GetBlobsAsync(prefix: prefix))
            {
                // Skip if it's a directory (ends with /)
                if (blobItem.Name.EndsWith("/")) continue;

                // Get only image files
                var extension = System.IO.Path.GetExtension(blobItem.Name).ToLower();
                if (new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }.Contains(extension))
                {
                    var blobClient = _containerClient.GetBlobClient(blobItem.Name);
                    
                    // Generate SAS URL with read permission for 1 hour
                    string imageUrl = GenerateSasUrl(blobClient);

                    var product = new Product
                    {
                        Name = System.IO.Path.GetFileNameWithoutExtension(blobItem.Name),
                        BlobName = blobItem.Name,
                        ImageUrl = imageUrl,
                        Title = System.IO.Path.GetFileNameWithoutExtension(blobItem.Name),
                        Price = 999,
                        Description = "Product description"
                    };

                    // Try to find matching product details from JSON
                    if (productDetails.TryGetValue(collection, out var collectionData) && collectionData is JsonElement collectionElement)
                    {
                        if (collectionElement.TryGetProperty(subcollection, out var subcollectionElement) && subcollectionElement.ValueKind == JsonValueKind.Array)
                        {
                            var matchingProduct = FindProductByIndex(subcollectionElement, productIndex);
                            if (matchingProduct.HasValue)
                            {
                                try
                                {
                                    product.Title = matchingProduct.Value.GetProperty("Tittle").GetString() ?? product.Name;
                                    product.Price = matchingProduct.Value.GetProperty("Price").GetDecimal();
                                    product.Description = matchingProduct.Value.GetProperty("Desc").GetString() ?? "Product description";
                                }
                                catch (Exception ex)
                                {
                                    System.Diagnostics.Debug.WriteLine($"Error reading product details: {ex.Message}");
                                }
                            }
                        }
                    }

                    products.Add(product);
                    productIndex++;
                }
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

        private string GenerateSasUrl(BlobClient blobClient)
        {
            try
            {
                var connectionString = _configuration["AzureStorage:ConnectionString"] ?? "";
                
                // Extract account name and key from connection string
                var accountName = ExtractAccountName(connectionString);
                var accountKey = ExtractAccountKey(connectionString);

                if (!string.IsNullOrEmpty(accountKey) && !string.IsNullOrEmpty(accountName))
                {
                    // Create SAS builder with read permission
                    var sasBuilder = new BlobSasBuilder()
                    {
                        BlobContainerName = _containerClient.Name,
                        BlobName = blobClient.Name,
                        ExpiresOn = DateTimeOffset.UtcNow.AddHours(24),
                        Protocol = SasProtocol.Https
                    };

                    // Add read permission
                    sasBuilder.SetPermissions(BlobSasPermissions.Read);

                    // Generate SAS token
                    var storageSharedKeyCredential = new Azure.Storage.StorageSharedKeyCredential(accountName, accountKey);
                    var sasToken = sasBuilder.ToSasQueryParameters(storageSharedKeyCredential).ToString();
                    return $"{blobClient.Uri}?{sasToken}";
                }
                
                // If we can't generate SAS, try using the blob URI directly
                return blobClient.Uri.ToString();
            }
            catch (Exception ex)
            {
                // Fallback to regular URI
                System.Diagnostics.Debug.WriteLine($"SAS generation failed: {ex.Message}");
                return blobClient.Uri.ToString();
            }
        }

        private string ExtractAccountName(string connectionString)
        {
            var parts = connectionString.Split(';');
            var accountNamePart = parts.FirstOrDefault(p => p.StartsWith("AccountName="));
            return accountNamePart?.Replace("AccountName=", "") ?? "";
        }

        private string ExtractAccountKey(string connectionString)
        {
            var parts = connectionString.Split(';');
            var keyPart = parts.FirstOrDefault(p => p.StartsWith("AccountKey="));
            return keyPart?.Replace("AccountKey=", "") ?? "";
        }
    }
}

