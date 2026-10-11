using Azure;
using Azure.Data.Tables;
using CoffeeNChill.Functions.Properties.DTOs;
using CoffeeNChill.Functions.Properties.Interfaces;
using CoffeeNChill.Functions.Properties.Models;

namespace CoffeeNChill.Functions.Properties.Services
{
    public class TableStorageService : ITableStorageService
    {
        private readonly TableClient _tableClient;

        public TableStorageService(string connectionString, string tableName = "MenuItems")
        {
            _tableClient = new TableClient(connectionString, tableName);
            _tableClient.CreateIfNotExists();
        }

        public async Task<MenuItem> CreateMenuItemAsync(CreateMenuItemRequest request)
        {
            var entity = new MenuItem
            {
                PartitionKey = request.Category,
                // Use a generated unique RowKey to avoid EntityAlreadyExists when SKU collides
                RowKey = Guid.NewGuid().ToString(),
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                IsAvailable = request.IsAvailable
            };

            await _tableClient.AddEntityAsync(entity);
            return entity;
        }

        public async Task<List<MenuItem>> GetAllMenuItemsAsync()
        {
            var results = new List<MenuItem>();
            await foreach (var item in _tableClient.QueryAsync<MenuItem>())
            {
                results.Add(item);
            }
            return results;
        }

        public async Task<List<MenuItem>> GetMenuItemsByCategoryAsync(string category)
        {
            var results = new List<MenuItem>();
            await foreach (var item in _tableClient.QueryAsync<MenuItem>(x => x.PartitionKey == category))
            {
                results.Add(item);
            }
            return results;
        }

        public async Task<MenuItem?> GetMenuItemByIdAsync(string category, string sku)
        {
            try
            {
                var response = await _tableClient.GetEntityAsync<MenuItem>(category, sku);
                return response.Value;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                return null;
            }
        }

        public async Task<MenuItem> UpdateMenuItemAsync(string category, string sku, UpdateMenuItemRequest updatedMenuItem)
        {
            // Note: UpdateMenuItemRequest fields are nullable to support partial updates
            // at the Function layer (missing fields are merged in from the existing
            // entity before this method is called). By the time we get here every field
            // should already be populated, but we fall back to safe defaults just in
            // case this method is ever called directly with a partial request.
            var entity = new MenuItem
            {
                PartitionKey = category,
                RowKey = sku,
                Name = updatedMenuItem.Name ?? string.Empty,
                Description = updatedMenuItem.Description ?? string.Empty,
                Price = updatedMenuItem.Price ?? 0,
                IsAvailable = updatedMenuItem.IsAvailable ?? false
            };

            await _tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace);
            return entity;
        }

        public async Task<bool> DeleteMenuItemAsync(string category, string sku)
        {
            try
            {
                await _tableClient.DeleteEntityAsync(category, sku);
                return true;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                return false;
            }
        }
    }
}