using CoffeeNChill.Gateway.Clients;
using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Mapping;

/// <summary>Maps between the public gateway DTOs and the Functions contracts.</summary>
public static class MappingExtensions
{
    public static MenuItemResponse ToResponse(this FunctionsMenuItem src) => new()
    {
        Category = src.PartitionKey,
        Id = src.RowKey,
        Name = src.Name,
        Description = src.Description,
        Price = src.Price,
        IsAvailable = src.IsAvailable,
        LastModified = src.Timestamp
    };

    public static FunctionsCreateMenuItemRequest ToFunctionsRequest(this CreateMenuItemDto dto) => new()
    {
        Category = dto.Category.Trim(),
        SKU = dto.Sku.Trim(),
        Name = dto.Name.Trim(),
        Description = dto.Description?.Trim() ?? string.Empty,
        Price = dto.Price,
        IsAvailable = dto.IsAvailable
    };

    public static FunctionsUpdateMenuItemRequest ToFunctionsRequest(this UpdateMenuItemDto dto) => new()
    {
        Name = dto.Name?.Trim(),
        Description = dto.Description?.Trim(),
        Price = dto.Price,
        IsAvailable = dto.IsAvailable
    };

    public static FunctionsCreateOrderRequest ToFunctionsRequest(this QueueOrderDto dto, string orderId) => new()
    {
        OrderId = orderId,
        CustomerName = dto.CustomerName.Trim(),
        SelectedItemSKUs = dto.SelectedItemSKUs.Select(s => s.Trim()).ToList(),
        TotalPrice = dto.TotalPrice
    };

    public static QueueOrderResponse ToResponse(this FunctionsQueueOrderResult src) => new()
    {
        Message = src.Message,
        OrderId = src.OrderId,
        Status = src.Status,
        OrderTimestamp = src.OrderTimestamp
    };
}
