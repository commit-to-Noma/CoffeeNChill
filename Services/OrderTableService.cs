using Azure.Data.Tables;
using CoffeeNChill.Functions.Properties.Interfaces;
using CoffeeNChill.Functions.Properties.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Properties.Services
{
    public class OrderTableService : IOrderTableService
    {
        private const string TableName = "Orders";

        private readonly TableClient _tableClient;
        private readonly ILogger<OrderTableService> _logger;

        public OrderTableService(IConfiguration configuration, ILogger<OrderTableService> logger)
        {
            _logger = logger;

            string connectionString = configuration["AzureWebJobsStorage"]
                ?? throw new InvalidOperationException("AzureWebJobsStorage connection string is not configured.");

            _tableClient = new TableClient(connectionString, TableName);
        }

        public async Task CreateOrderAsync(OrderEntity order)
        {
            await _tableClient.CreateIfNotExistsAsync();
            await _tableClient.UpsertEntityAsync(order);
            _logger.LogInformation("Order {OrderId} saved to table {Table}.", order.OrderId, TableName);
        }

        public async Task UpdateOrderStatusAsync(string partitionKey, string orderId, string status)
        {
            var response = await _tableClient.GetEntityAsync<OrderEntity>(partitionKey, orderId);
            var entity = response.Value;
            entity.Status = status;
            entity.LastUpdated = DateTimeOffset.UtcNow;
            await _tableClient.UpdateEntityAsync(entity, entity.ETag, TableUpdateMode.Replace);
        }
    }
}
