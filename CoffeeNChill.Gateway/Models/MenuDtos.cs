using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.Models;

/// <summary>Request body for creating a menu item.</summary>
public class CreateMenuItemDto
{
    /// <summary>Menu category (stored as the table PartitionKey). Cannot contain / \ # ?</summary>
    /// <example>Coffee</example>
    [Required, StringLength(50)]
    [RegularExpression(@"^[^/\\#?]+$", ErrorMessage = "Category cannot contain / \\ # or ?")]
    public string Category { get; set; } = string.Empty;

    /// <summary>Stock keeping unit shown to staff.</summary>
    /// <example>COF-001</example>
    [Required, StringLength(50)]
    public string Sku { get; set; } = string.Empty;

    /// <example>Flat White</example>
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <example>Double espresso with steamed milk</example>
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <example>38.5</example>
    [Range(0, 100000)]
    public double Price { get; set; }

    /// <example>true</example>
    public bool IsAvailable { get; set; } = true;
}

/// <summary>
/// Request body for updating a menu item. Every field is optional: anything left out keeps its stored value.
/// </summary>
public class UpdateMenuItemDto
{
    /// <example>Flat White (Large)</example>
    [StringLength(100)]
    public string? Name { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    /// <example>42</example>
    [Range(0, 100000)]
    public double? Price { get; set; }

    /// <example>false</example>
    public bool? IsAvailable { get; set; }
}

/// <summary>A menu item as returned by the gateway.</summary>
public class MenuItemResponse
{
    /// <summary>Category the item belongs to.</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Unique item id (use with category for item, update and delete calls).</summary>
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double Price { get; set; }
    public bool IsAvailable { get; set; }

    /// <summary>Last time the row changed in Table Storage.</summary>
    public DateTimeOffset? LastModified { get; set; }
}
