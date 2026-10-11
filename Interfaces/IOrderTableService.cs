using CoffeeNChill.Functions.Properties.Models;

namespace CoffeeNChill.Functions.Properties.Interfaces
{
    public interface IOrderTableService
    {
        Task CreateOrderAsync(OrderEntity order);
        Task UpdateOrderStatusAsync(string partitionKey, string orderId, string status);
    }
}
