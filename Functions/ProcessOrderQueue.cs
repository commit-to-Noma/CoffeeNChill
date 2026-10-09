using System.Text.Json;
using Azure.Data.Tables;
using CoffeeNChill.Functions.Properties.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions
{
    public class ProcessOrderQueue
    {
        private readonly ILogger<ProcessOrderQueue> _logger;
        private readonly TableClient _tableClient;

        public ProcessOrderQueue(ILogger<ProcessOrderQueue> logger)
        {
            _logger = logger;

            string connectionString = Environment.GetEnvironmentVariable("AzureWebJobsStorage")
                ?? "UseDevelopmentStorage=true";

            _tableClient = new TableClient(connectionString, "Orders");
            _tableClient.CreateIfNotExists();
        }

        [Function("ProcessOrderQueue")]
        public async Task Run(
            [QueueTrigger("order-processing-queue", Connection = "AzureWebJobsStorage")] string messageText)
        {
            _logger.LogInformation($"[ProcessOrderQueue] Received message: {messageText}");

            try
            {
                // Deserialize the OrderMessage payload sent by Person 1's producer
                var order = JsonSerializer.Deserialize<OrderMessage>(messageText, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (order == null || string.IsNullOrWhiteSpace(order.OrderId))
                {
                    _logger.LogError("[ProcessOrderQueue] Invalid payload or missing OrderId.");
                    return;
                }

                // PartitionKey based on order date
                string partitionKey = order.OrderTimestamp.ToString("yyyy-MM-dd");

                var entity = new OrderEntity
                {
                    PartitionKey = partitionKey,
                    RowKey = order.OrderId,
                    CustomerName = order.CustomerName,
                    SelectedItemSKUs = JsonSerializer.Serialize(order.SelectedItemSKUs),
                    TotalPrice = Convert.ToDouble(order.TotalPrice),
                    OrderTimestamp = order.OrderTimestamp,
                    Status = "Received"
                };

                // Step 1: Initial state -> Received
                await _tableClient.UpsertEntityAsync(entity);
                _logger.LogInformation($"[Order {order.OrderId}] Status: Received");

                // Step 2: Transition -> Preparing
                await Task.Delay(2000);
                entity.Status = "Preparing";
                await _tableClient.UpsertEntityAsync(entity);
                _logger.LogInformation($"[Order {order.OrderId}] Status: Preparing");

                // Step 3: Transition -> Ready
                await Task.Delay(3000);
                entity.Status = "Ready";
                await _tableClient.UpsertEntityAsync(entity);
                _logger.LogInformation($"[Order {order.OrderId}] Status: Ready");

                // Step 4: Transition -> Collected
                await Task.Delay(2000);
                entity.Status = "Collected";
                await _tableClient.UpsertEntityAsync(entity);
                _logger.LogInformation($"[Order {order.OrderId}] Status: Collected");
            }
            catch (Exception ex)
            {
                _logger.LogError($"[ProcessOrderQueue] Error processing order: {ex.Message}");
                // Re-throw exception so Azure Functions handles retries and poison queue routing
                throw;
            }
        }
    }
}