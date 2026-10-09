using Azure;
using Azure.Data.Tables;

namespace CoffeeNChill.Functions.Properties.Models
{
    public class OrderEntity : ITableEntity
    {
        // PartitionKey: OrderDate (yyyy-MM-dd)
        public string PartitionKey { get; set; } = default!;

        // RowKey: OrderId (e.g., ORD-2026-8801)
        public string RowKey { get; set; } = default!;

        public string CustomerName { get; set; } = string.Empty;

        // Serialized array/list of SKUs
        public string SelectedItemSKUs { get; set; } = string.Empty;

        public double TotalPrice { get; set; }

        // Lifecycle Status: Received -> Preparing -> Ready -> Collected
        public string Status { get; set; } = "Received";

        public DateTimeOffset OrderTimestamp { get; set; }

        // ITableEntity implementation properties
        public ETag ETag { get; set; }
        public DateTimeOffset? Timestamp { get; set; }
    }
}