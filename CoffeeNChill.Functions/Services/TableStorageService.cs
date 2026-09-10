using Azure.Data.Tables;
using CoffeeNChill.Functions.Models;

namespace CoffeeNChill.Functions.Services;

public class TableStorageService : ITableStorageService
{
    private readonly TableClient _tableClient;

    public TableStorageService()
    {
        _tableClient = new TableClient(
            "UseDevelopmentStorage=true",
            "MenuItems");

        _tableClient.CreateIfNotExists();
    }

    public async Task CreateMenuItemAsync(MenuItem menuItem)
    {
        var entity = new TableEntity(
            menuItem.Category,
            menuItem.SKU)
        {
            ["Name"] = menuItem.Name,
            ["Description"] = menuItem.Description,
            ["Price"] = menuItem.Price,
            ["IsAvailable"] = menuItem.IsAvailable
        };

        await _tableClient.AddEntityAsync(entity);
    }

    public async Task<List<MenuItem>> GetAllMenuItemsAsync()
    {
        var menuItems = new List<MenuItem>();

        await foreach (var entity in
            _tableClient.QueryAsync<TableEntity>())
        {
            menuItems.Add(new MenuItem
            {
                Category = entity.PartitionKey,
                SKU = entity.RowKey,
                Name = entity.GetString("Name") ?? string.Empty,
                Description = entity.GetString("Description") ?? string.Empty,
                Price = entity.GetDouble("Price") ?? 0,
                IsAvailable = entity.GetBoolean("IsAvailable") ?? false
            });
        }

        return menuItems;
    }

    public async Task<MenuItem?> GetMenuItemAsync(
        string category,
        string sku)
    {
        try
        {
            var result = await _tableClient.GetEntityAsync<TableEntity>(
                category,
                sku);

            var entity = result.Value;

            return new MenuItem
            {
                Category = entity.PartitionKey,
                SKU = entity.RowKey,
                Name = entity.GetString("Name") ?? string.Empty,
                Description = entity.GetString("Description") ?? string.Empty,
                Price = entity.GetDouble("Price") ?? 0,
                IsAvailable = entity.GetBoolean("IsAvailable") ?? false
            };
        }
        catch (Azure.RequestFailedException)
        {
            return null;
        }
    }

    public async Task UpdateMenuItemAsync(MenuItem menuItem)
    {
        var entity = new TableEntity(
            menuItem.Category,
            menuItem.SKU)
        {
            ["Name"] = menuItem.Name,
            ["Description"] = menuItem.Description,
            ["Price"] = menuItem.Price,
            ["IsAvailable"] = menuItem.IsAvailable
        };

        await _tableClient.UpsertEntityAsync(entity);
    }

    public async Task DeleteMenuItemAsync(
        string category,
        string sku)
    {
        await _tableClient.DeleteEntityAsync(
            category,
            sku);
    }
}