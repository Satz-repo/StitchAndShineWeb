using Microsoft.AspNetCore.Mvc;
using StitchAndShine.Web.Services;
using System.Threading.Tasks;
using Azure.Storage.Blobs;

namespace StitchAndShine.Web.Controllers
{
    public class CatalogController : Controller
    {
        private readonly IProductService _productService;
        private readonly IConfiguration _configuration;

        public CatalogController(IProductService productService, IConfiguration configuration)
        {
            _productService = productService;
            _configuration = configuration;
        }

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

        // Debug endpoint - list all blobs in a collection
        public async Task<IActionResult> Debug(string collection = "", string subcollection = "")
        {
            var connectionString = _configuration["AzureStorage:ConnectionString"];
            var containerName = _configuration["AzureStorage:ContainerName"];
            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

            var blobList = new System.Collections.Generic.List<string>();
            
            if (string.IsNullOrEmpty(collection) && string.IsNullOrEmpty(subcollection))
            {
                // List all blobs
                await foreach (var blob in containerClient.GetBlobsAsync())
                {
                    blobList.Add(blob.Name);
                }
                return Content($"All blobs in container '{containerName}':\n\n" + string.Join("\n", blobList), "text/plain");
            }
            else
            {
                // List blobs in specific collection
                var prefix = $"{collection}/{subcollection}/".TrimEnd('/') + "/";
                await foreach (var blob in containerClient.GetBlobsAsync(prefix: prefix))
                {
                    blobList.Add(blob.Name);
                }
                return Content($"Blobs matching prefix '{prefix}':\n\nFound {blobList.Count} items:\n\n" + string.Join("\n", blobList), "text/plain");
            }
        }

        // Load products from a specific collection and subcollection
        public async Task<IActionResult> Collection(string collection, string subcollection)
        {
            var products = await _productService.GetProductsByCollectionAsync(collection, subcollection);
            ViewData["CollectionName"] = subcollection;
            ViewData["ParentCollection"] = collection;
            return View(products);
        }
    }
}
