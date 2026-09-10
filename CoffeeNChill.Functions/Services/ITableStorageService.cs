using CoffeeNChill.Functions.Models;

namespace CoffeeNChill.Functions.Services
{
    public interface ITableStorageService
    {
        Task CreateMenuItemAsync(MenuItem menuItem);

        Task<List<MenuItem>> GetAllMenuItemsAsync();

        Task<MenuItem?> GetMenuItemAsync(
            string category,
            string sku);

        Task UpdateMenuItemAsync(MenuItem menuItem);

        Task DeleteMenuItemAsync(
            string category,
            string sku);
    }
}