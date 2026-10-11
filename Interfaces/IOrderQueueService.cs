using CoffeeNChill.Functions.Properties.Models;

namespace CoffeeNChill.Functions.Properties.Interfaces
{
    public interface IOrderQueueService
    {
        Task SendOrderAsync(Order order);
    }
}
