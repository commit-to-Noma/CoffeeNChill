using System.Net;
using System.Text.Json;
using CoffeeNChill.Functions.Models;
using CoffeeNChill.Functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions;

public class CreateMenuItemFunction
{
    private readonly TableStorageService _tableStorageService;
    private readonly ILogger<CreateMenuItemFunction> _logger;

    public CreateMenuItemFunction(
        TableStorageService tableStorageService,
        ILogger<CreateMenuItemFunction> logger)
    {
        _tableStorageService = tableStorageService;
        _logger = logger;
    }

    [Function("CreateMenuItem")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(
            AuthorizationLevel.Function,
            "post",
            Route = "menuitems")]
        HttpRequestData req)
    {
        try
        {
            var menuItem =
                await JsonSerializer.DeserializeAsync<MenuItem>(
                    req.Body,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

            if (menuItem == null)
            {
                var badResponse =
                    req.CreateResponse(HttpStatusCode.BadRequest);

                await badResponse.WriteStringAsync(
                    "Invalid menu item data.");

                return badResponse;
            }

            await _tableStorageService.CreateMenuItemAsync(menuItem);

            var response =
                req.CreateResponse(HttpStatusCode.Created);

            await response.WriteAsJsonAsync(menuItem);

            _logger.LogInformation(
                "Menu item {SKU} created successfully.",
                menuItem.SKU);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating menu item.");

            var response =
                req.CreateResponse(
                    HttpStatusCode.InternalServerError);

            await response.WriteStringAsync(
                "An error occurred while creating the menu item.");

            return response;
        }
    }
}