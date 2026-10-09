namespace CoffeeNChill.Functions.Properties.DTOs
{
    /// <summary>
    /// Request body accepted by POST /api/orders/queue.
    /// OrderId and OrderTimestamp are optional - the server generates them when omitted.
    /// </summary>
    public class CreateOrderRequest
    {
        // Optional. Format ORD-YYYY-XXXX. Generated server-side if not supplied.
        public string? OrderId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public List<string> SelectedItemSKUs { get; set; } = new();

        public decimal TotalPrice { get; set; }

        // Optional. Set to the current UTC time if not supplied.
        public DateTime? OrderTimestamp { get; set; }
    }
}
