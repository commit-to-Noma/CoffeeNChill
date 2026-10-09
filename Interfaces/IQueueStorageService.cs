using CoffeeNChill.Functions.Properties.Models;

namespace CoffeeNChill.Functions.Properties.Interfaces
{
    public interface IQueueStorageService
    {
        /// <summary>
        /// Serializes the order to JSON and adds it to order-processing-queue.
        /// </summary>
        Task SendOrderAsync(OrderMessage order);
    }
}
