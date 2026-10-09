namespace CoffeeNChill.Functions.Properties.Models
{
    /// <summary>
    /// The order payload that is serialized to JSON and placed on order-processing-queue.
    /// The queue-triggered function (next step) deserializes this back into an object.
    /// Property names match the JSON contract in the brief (PascalCase).
    /// </summary>
    public class OrderMessage
    {
        // Unique order reference, e.g. "ORD-2026-8801"
        public string OrderId { get; set; } = string.Empty;

        // Name of the student placing the order
        public string CustomerName { get; set; } = string.Empty;

        // SKUs of the menu items ordered, e.g. ["COF-001", "PAS-104"]
        public List<string> SelectedItemSKUs { get; set; } = new();

        // Total price of the order
        public decimal TotalPrice { get; set; }

        // UTC time the order was placed
        public DateTime OrderTimestamp { get; set; }
    }
}
