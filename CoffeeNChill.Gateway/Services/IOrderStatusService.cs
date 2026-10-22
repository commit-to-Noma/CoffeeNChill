using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Services;

public interface IOrderStatusService
{
    /// <summary>Sets the status of an existing order. Returns null when the order does not exist.</summary>
    Task<OrderStatusResponse?> UpdateStatusAsync(string orderId, string status, CancellationToken ct);
}
