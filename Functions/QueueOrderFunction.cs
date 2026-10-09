using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Azure;
using CoffeeNChill.Functions.Properties.DTOs;
using CoffeeNChill.Functions.Properties.Interfaces;
using CoffeeNChill.Functions.Properties.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Properties.Functions
{
    /// <summary>
    /// Queue producer: POST /api/orders/queue
    /// Validates the order, serializes it to JSON and pushes it onto order-processing-queue.
    /// Returns 202 Accepted straight away so the student is not blocked while the order is prepared.
    /// </summary>
    public class QueueOrderFunction
    {
        // ORD-2026-8801 style order ids
        private static readonly Regex OrderIdPattern = new(@"^ORD-\d{4}-[A-Z0-9]{3,}$", RegexOptions.Compiled);

        private readonly IQueueStorageService _queueService;
        private readonly ILogger<QueueOrderFunction> _logger;

        public QueueOrderFunction(IQueueStorageService queueService, ILogger<QueueOrderFunction> logger)
        {
            _queueService = queueService;
            _logger = logger;
        }

        [Function("QueueOrder")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "orders/queue")] HttpRequestData req)
        {
            // 1. Read and parse the body
            var body = await req.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(body))
                return await BadRequest(req, "Request body is required.");

            CreateOrderRequest? request;
            try
            {
                request = JsonSerializer.Deserialize<CreateOrderRequest>(body,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Order request contained malformed JSON.");
                return await BadRequest(req, "Request body is not valid JSON.");
            }

            if (request is null)
                return await BadRequest(req, "Invalid request body.");

            // 2. Validate the order fields
            var validationError = Validate(request);
            if (validationError is not null)
                return await BadRequest(req, validationError);

            // 3. Build the queue message (generate id / timestamp when the client did not send them)
            var order = new OrderMessage
            {
                OrderId = string.IsNullOrWhiteSpace(request.OrderId)
                    ? GenerateOrderId()
                    : request.OrderId.Trim(),
                CustomerName = request.CustomerName.Trim(),
                SelectedItemSKUs = request.SelectedItemSKUs.Select(s => s.Trim()).ToList(),
                TotalPrice = request.TotalPrice,
                OrderTimestamp = request.OrderTimestamp?.ToUniversalTime() ?? DateTime.UtcNow
            };

            // 4. Push onto the queue
            try
            {
                await _queueService.SendOrderAsync(order);
            }
            catch (Exception ex) when (ex is RequestFailedException || ex is AggregateException)
            {
                // Azurite / storage not reachable
                _logger.LogError(ex, "Failed to add order {OrderId} to the queue.", order.OrderId);
                var unavailable = req.CreateResponse(HttpStatusCode.ServiceUnavailable);
                await unavailable.WriteStringAsync("Order could not be queued right now. Please try again shortly.");
                return unavailable;
            }

            _logger.LogInformation("Order {OrderId} queued for {Customer}.", order.OrderId, order.CustomerName);

            // 202 Accepted = received and queued, not yet processed
            var response = req.CreateResponse(HttpStatusCode.Accepted);
            await response.WriteAsJsonAsync(new
            {
                message = "Order accepted and queued for processing.",
                order
            });
            return response;
        }

        /// <summary>Returns an error message, or null when the order is valid.</summary>
        private static string? Validate(CreateOrderRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.CustomerName))
                return "CustomerName cannot be empty.";

            if (request.SelectedItemSKUs is null || request.SelectedItemSKUs.Count == 0)
                return "SelectedItemSKUs must contain at least one item.";

            if (request.SelectedItemSKUs.Any(string.IsNullOrWhiteSpace))
                return "SelectedItemSKUs cannot contain empty values.";

            if (request.TotalPrice <= 0)
                return "TotalPrice must be greater than zero.";

            if (!string.IsNullOrWhiteSpace(request.OrderId) && !OrderIdPattern.IsMatch(request.OrderId.Trim()))
                return "OrderId must look like ORD-2026-8801.";

            return null;
        }

        // e.g. ORD-2026-A3F9C1
        private static string GenerateOrderId() =>
            $"ORD-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        private static async Task<HttpResponseData> BadRequest(HttpRequestData req, string message)
        {
            var response = req.CreateResponse(HttpStatusCode.BadRequest);
            await response.WriteStringAsync(message);
            return response;
        }
    }
}
