using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoffeeNChill.Functions.Properties.DTOs
{
    public class UpdateMenuItemRequest
    {
        // Define properties for the menu item update request
        public string? Category { get; set; }

        //  RowKey is typically a unique identifier for the entity within a partition
        public string? SKU { get; set; }

        //  Name of the menu item. Nullable so the client can update just price/availability
        //  without needing to resend the name.
        public string? Name { get; set; }

        //  Description of the menu item. Nullable for the same reason as Name.
        public string? Description { get; set; }

        //  Price of the menu item. Nullable so it can be omitted on a partial update.
        public double? Price { get; set; }

        //  Availability status of the menu item. Nullable so it can be omitted on a
        //  partial update.
        public bool? IsAvailable { get; set; }
    }
}