using System.Text.Json;
using CoffeeNChill.Functions.Properties.Interfaces;
using CoffeeNChill.Functions.Properties.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Properties.Functions
{
    public class ProcessOrderQueue
    {
        private readonly IOrderTableService _orderTableService;
        private readonly ILogger<ProcessOrderQueue> _logger;

        public ProcessOrderQueue(IOrderTableService orderTableService, ILogger<ProcessOrderQueue> logger)
        {
            _orderTableService = orderTableService;
            _logger = logger;
        }

        [Function("ProcessOrderQueue")]
        public async Task Run(
            [QueueTrigger("order-processing-queue", Connection = "AzureWebJobsStorage")] string queueMessage)
        {
            _logger.LogInformation("Queue message received: {QueueMessage}", queueMessage);

            try
            {
                // Deserialization: JSON queue message -> Order object
                Order? order = JsonSerializer.Deserialize<Order>(queueMessage,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (order == null)
                    throw new InvalidOperationException("Queue message could not be deserialized into an Order.");

                if (string.IsNullOrWhiteSpace(order.OrderId))
                    throw new InvalidOperationException("Queue message does not contain a valid OrderId.");

                string partitionKey = order.OrderTimestamp.UtcDateTime.ToString("yyyy-MM-dd");

                var orderEntity = new OrderEntity
                {
                    PartitionKey = partitionKey,
                    RowKey = order.OrderId,
                    OrderId = order.OrderId,
                    CustomerName = order.CustomerName,
                    SelectedItemSKUs = JsonSerializer.Serialize(order.SelectedItemSKUs),
                    TotalPrice = Convert.ToDouble(order.TotalPrice),
                    OrderTimestamp = order.OrderTimestamp,
                    Status = "Received",
                    LastUpdated = DateTimeOffset.UtcNow
                };

                await _orderTableService.CreateOrderAsync(orderEntity);
                _logger.LogInformation("Order {OrderId} status: Received.", order.OrderId);

                await Task.Delay(2000);
                await _orderTableService.UpdateOrderStatusAsync(partitionKey, order.OrderId, "Preparing");
                _logger.LogInformation("Order {OrderId} status: Preparing.", order.OrderId);

                await Task.Delay(2000);
                await _orderTableService.UpdateOrderStatusAsync(partitionKey, order.OrderId, "Ready");
                _logger.LogInformation("Order {OrderId} status: Ready.", order.OrderId);

                await Task.Delay(2000);
                await _orderTableService.UpdateOrderStatusAsync(partitionKey, order.OrderId, "Collected");
                _logger.LogInformation("Order {OrderId} status: Collected.", order.OrderId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process queue message: {QueueMessage}", queueMessage);
                throw;
            }
        }
    }
}
