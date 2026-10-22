using Azure;
using Azure.Data.Tables;

namespace CoffeeNChill.Functions.Properties.Models
{
    public class UserEntity : ITableEntity
    {
        // PartitionKey = Role ("Admin", "Staff", "Customer")[cite: 1]
        public string PartitionKey { get; set; } = default!;

        // RowKey = Email (e.g., barista@coffeenchill.ac.za)[cite: 1]
        public string RowKey { get; set; } = default!;

        public string PasswordHash { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public ETag ETag { get; set; }
        public DateTimeOffset? Timestamp { get; set; }
    }
}