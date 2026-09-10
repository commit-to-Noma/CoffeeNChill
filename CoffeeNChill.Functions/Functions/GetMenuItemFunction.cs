using System.Net;
using CoffeeNChill.Functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions
{
    public class GetMenuItemFunction
    {
        private readonly ITableStorageService _tableStorageService;
        private readonly ILogger<GetMenuItemFunction> _logger;

        public GetMenuItemFunction(
            ITableStorageService tableStorageService,
            ILogger<GetMenuItemFunction> logger)
        {
            _tableStorageService = tableStorageService;
            _logger = logger;
        }

        [Function("GetMenuItem")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(
                AuthorizationLevel.Function,
                "get",
                Route = "menuitems/{category}/{sku}")] HttpRequestData req,
            string category,
            string sku)
        {
            _logger.LogInformation(
                "Getting menu item {Category}/{SKU}",
                category,
                sku);

            var menuItem =
                await _tableStorageService.GetMenuItemAsync(category, sku);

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

            var response =
                req.CreateResponse(HttpStatusCode.OK);

            await response.WriteAsJsonAsync(menuItem);

            return response;
        }
    }
}