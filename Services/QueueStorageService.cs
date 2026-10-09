using System.Text.Json;
using Azure.Storage.Queues;
using CoffeeNChill.Functions.Properties.Interfaces;
using CoffeeNChill.Functions.Properties.Models;

namespace CoffeeNChill.Functions.Properties.Services
{
    public class QueueStorageService : IQueueStorageService
    {
        // Name of the queue the ProcessOrderQueue function listens on
        public const string OrderQueueName = "order-processing-queue";

        private readonly QueueClient _queueClient;

        public QueueStorageService(string connectionString)
        {
            // The Functions queue trigger expects Base64-encoded messages by default,
            // so we encode on send to make sure the trigger can decode them.
            var options = new QueueClientOptions
            {
                MessageEncoding = QueueMessageEncoding.Base64
            };

            _queueClient = new QueueClient(connectionString, OrderQueueName, options);
        }

        public async Task SendOrderAsync(OrderMessage order)
        {
            // Created here (not in the constructor) so the host still starts if Azurite is slow to come up
            await _queueClient.CreateIfNotExistsAsync();

            // Order object -> JSON string -> queue message
            var json = JsonSerializer.Serialize(order);
            await _queueClient.SendMessageAsync(json);
        }
    }
}
