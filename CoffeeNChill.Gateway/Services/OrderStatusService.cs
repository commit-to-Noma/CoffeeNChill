
using Azure;
using Azure.Data.Tables;
using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Services;

/// <summary>
/// Updates the status of orders stored in the Orders Azure Table.
/// Orders use the order date as PartitionKey and OrderId as RowKey.
/// </summary>
public class OrderStatusService : IOrderStatusService
{
    private const string TableName = "Orders";

    private readonly TableClient _table;
    private readonly ILogger<OrderStatusService> _logger;

    public OrderStatusService(
        IConfiguration configuration,
        ILogger<OrderStatusService> logger)
    {
        _logger = logger;

        var connectionString =
            configuration.GetConnectionString("AzureWebJobsStorage")
            ?? "UseDevelopmentStorage=true";

        _table = new TableClient(connectionString, TableName);
    }

    public async Task<OrderStatusResponse?> UpdateStatusAsync(
        string orderId,
        string status,
        CancellationToken ct)
    {
        try
        {
            var filter = TableClient.CreateQueryFilter(
                $"RowKey eq {orderId}");

            TableEntity? entity = null;

            await foreach (var found in _table.QueryAsync<TableEntity>(
                filter: filter,
                maxPerPage: 1,
                cancellationToken: ct))
            {
                entity = found;
                break;
            }

            if (entity is null)
                return null;

            var previous = entity.GetString("Status");
            var now = DateTimeOffset.UtcNow;

            entity["Status"] = status;
            entity["LastUpdated"] = now;

            await _table.UpdateEntityAsync(
                entity,
                ETag.All,
                TableUpdateMode.Merge,
                ct);

            _logger.LogInformation(
                "Order {OrderId} status changed from {Previous} to {Status}",
                orderId,
                previous,
                status);

            return new OrderStatusResponse
            {
                OrderId = orderId,
                PreviousStatus = previous,
                Status = status,
                LastUpdated = now
            };
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            _logger.LogWarning(
                "Order {OrderId} was not found in the Orders table.",
                orderId);

            return null;
        }
    }
}
