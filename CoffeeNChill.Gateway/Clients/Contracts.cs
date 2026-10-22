namespace CoffeeNChill.Gateway.Clients;

// Shapes the Functions app sends/receives. Kept separate from the public DTOs so the
// gateway contract can change without touching the Functions (and vice versa).

public class FunctionsMenuItem
{
    public string PartitionKey { get; set; } = string.Empty;
    public string RowKey { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double Price { get; set; }
    public bool IsAvailable { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
}

public class FunctionsCreateMenuItemRequest
{
    public string Category { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double Price { get; set; }
    public bool IsAvailable { get; set; }
}

public class FunctionsUpdateMenuItemRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public double? Price { get; set; }
    public bool? IsAvailable { get; set; }
}

public class FunctionsCreateOrderRequest
{
    public string OrderId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public List<string> SelectedItemSKUs { get; set; } = new();
    public decimal TotalPrice { get; set; }
}

public class FunctionsQueueOrderResult
{
    public string Message { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset? OrderTimestamp { get; set; }
}

/// <summary>Thrown when the Functions app answers with a non-success status.</summary>
public class FunctionsApiException : Exception
{
    public System.Net.HttpStatusCode StatusCode { get; }

    public FunctionsApiException(System.Net.HttpStatusCode statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}
