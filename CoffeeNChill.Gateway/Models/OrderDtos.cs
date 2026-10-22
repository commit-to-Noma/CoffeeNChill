using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.Models;

/// <summary>Request body for placing an order onto the processing queue.</summary>
public class QueueOrderDto
{
    /// <summary>Optional. A unique id is generated when omitted.</summary>
    /// <example>ORD-1001</example>
    [StringLength(50)]
    public string? OrderId { get; set; }

    /// <example>Sipho</example>
    [Required, StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>SKUs of the items ordered.</summary>
    [Required, MinLength(1)]
    public List<string> SelectedItemSKUs { get; set; } = new();

    /// <example>77</example>
    [Range(0.01, 1000000)]
    public decimal TotalPrice { get; set; }
}

/// <summary>Returned when an order was accepted onto the queue (HTTP 202).</summary>
public class QueueOrderResponse
{
    public string Message { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset? OrderTimestamp { get; set; }
}

/// <summary>Request body for changing an order's status.</summary>
public class UpdateOrderStatusDto
{
    /// <example>ORD-1001</example>
    [Required, StringLength(50)]
    public string OrderId { get; set; } = string.Empty;

    /// <summary>One of: Received, Preparing, Ready, Collected (not case sensitive).</summary>
    /// <example>Ready</example>
    [Required]
    public string Status { get; set; } = string.Empty;
}

/// <summary>Result of a status change.</summary>
public class OrderStatusResponse
{
    public string OrderId { get; set; } = string.Empty;
    public string? PreviousStatus { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset LastUpdated { get; set; }
}

/// <summary>The statuses an order moves through.</summary>
public static class OrderStatuses
{
    public static readonly string[] All = { "Received", "Preparing", "Ready", "Collected" };

    public static bool TryNormalize(string? input, out string normalized)
    {
        foreach (var s in All)
        {
            if (string.Equals(s, input?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                normalized = s;
                return true;
            }
        }
        normalized = string.Empty;
        return false;
    }
}
