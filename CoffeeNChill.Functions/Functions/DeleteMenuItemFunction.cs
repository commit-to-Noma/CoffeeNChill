using System.Net;
using CoffeeNChill.Functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions
{
    public class DeleteMenuItemFunction
    {
        private readonly ITableStorageService _tableStorageService;
        private readonly ILogger<DeleteMenuItemFunction> _logger;

        public DeleteMenuItemFunction(
            ITableStorageService tableStorageService,
            ILogger<DeleteMenuItemFunction> logger)
        {
            _tableStorageService = tableStorageService;
            _logger = logger;
        }

        [Function("DeleteMenuItem")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(
                AuthorizationLevel.Function,
                "delete",
                Route = "menuitems/{category}/{sku}")]
            HttpRequestData req,
            string category,
            string sku)
        {
            _logger.LogInformation(
                "Deleting menu item {Category}/{SKU}",
                category,
                sku);

            try
            {
                var menuItem =
                    await _tableStorageService.GetMenuItemAsync(
                        category,
                        sku);

                if (menuItem == null)
                {
                    var notFound =
                        req.CreateResponse(HttpStatusCode.NotFound);

                    await notFound.WriteAsJsonAsync(new
                    {
                        message = "Menu item not found."
                    });

                    return notFound;
                }

                await _tableStorageService.DeleteMenuItemAsync(
                    category,
                    sku);

                var response =
                    req.CreateResponse(HttpStatusCode.OK);

                await response.WriteAsJsonAsync(new
                {
                    message = "Menu item deleted successfully.",
                    category = category,
                    sku = sku
                });

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error deleting menu item.");

                var response =
                    req.CreateResponse(
                        HttpStatusCode.InternalServerError);

                await response.WriteAsJsonAsync(new
                {
                    message = "Error deleting menu item.",
                    error = ex.Message
                });

                return response;
            }
        }
    }
}