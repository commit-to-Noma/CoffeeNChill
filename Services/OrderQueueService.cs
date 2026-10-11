using System.Text.Json;
using Azure.Storage.Queues;
using CoffeeNChill.Functions.Properties.Interfaces;
using CoffeeNChill.Functions.Properties.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Properties.Services
{
    public class OrderQueueService : IOrderQueueService
    {
        private const string QueueName = "order-processing-queue";

        private readonly QueueClient _queueClient;
        private readonly ILogger<OrderQueueService> _logger;

        public OrderQueueService(IConfiguration configuration, ILogger<OrderQueueService> logger)
        {
            _logger = logger;

            string connectionString = configuration["AzureWebJobsStorage"]
                ?? throw new InvalidOperationException("AzureWebJobsStorage connection string is not configured.");

            var options = new QueueClientOptions { MessageEncoding = QueueMessageEncoding.Base64 };
            _queueClient = new QueueClient(connectionString, QueueName, options);
        }

        public async Task SendOrderAsync(Order order)
        {
            try
            {
                await _queueClient.CreateIfNotExistsAsync();

                // Serialization: Order object -> JSON string
                string jsonMessage = JsonSerializer.Serialize(order);
                await _queueClient.SendMessageAsync(jsonMessage);

                _logger.LogInformation("Order {OrderId} was added to queue {QueueName}.", order.OrderId, QueueName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add order {OrderId} to queue {QueueName}.", order.OrderId, QueueName);
                throw;
            }
        }
    }
}
