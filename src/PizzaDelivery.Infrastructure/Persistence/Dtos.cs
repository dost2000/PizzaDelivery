using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Infrastructure.Persistence;

// Plain storage shapes. They mirror the JSON files and contain no rules;
// all validation happens when they are mapped back to domain objects.

internal sealed class MenuDocument
{
    public List<MenuItemDto> Items { get; set; } = [];
    public List<ExtraDto> Extras { get; set; } = [];
    /// <summary>Null in menu.json files written before branches existed (they had "zones").</summary>
    public List<BranchDto>? Branches { get; set; }
}

internal sealed class BranchDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
}

internal sealed class MenuItemDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public Dictionary<PizzaSize, decimal> Prices { get; set; } = new();
    public List<string> AllowedExtraIds { get; set; } = [];
    public Dictionary<string, decimal> Recipe { get; set; } = new();
    public bool IsAvailable { get; set; } = true;
}

internal sealed class ExtraDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public Dictionary<string, decimal> Ingredients { get; set; } = new();
}

internal sealed class InventoryDocument
{
    public List<IngredientStockDto> Ingredients { get; set; } = [];

    /// <summary>Order number → ingredients taken for it (orders in Preparing).</summary>
    public Dictionary<string, Dictionary<string, decimal>> Reservations { get; set; } = new();
}

internal sealed class IngredientStockDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public IngredientUnit Unit { get; set; }
    public decimal Stock { get; set; }
}

internal sealed class OrderDto
{
    public string Number { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public ZoneSnapshotDto Zone { get; set; } = new();
    public OrderStatus Status { get; set; }
    public string? AppliedDiscountCode { get; set; }
    public List<OrderLineDto> Lines { get; set; } = [];
    public List<StatusHistoryDto> History { get; set; } = [];
}

internal sealed class ZoneSnapshotDto
{
    public string ZoneId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Fee { get; set; }
    public decimal? FreeDeliveryThreshold { get; set; }
    public DeliveryRouteDto? Route { get; set; }
}

internal sealed class DeliveryRouteDto
{
    public string BranchAddress { get; set; } = string.Empty;
    public decimal FromLatitude { get; set; }
    public decimal FromLongitude { get; set; }
    public decimal ToLatitude { get; set; }
    public decimal ToLongitude { get; set; }
    public decimal DistanceKm { get; set; }
    public int EstimatedMinutes { get; set; }
}

internal sealed class OrderLineDto
{
    public Guid Id { get; set; }
    public string MenuItemId { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public PizzaSize Size { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public List<ExtraSnapshotDto> Extras { get; set; } = [];
}

internal sealed class ExtraSnapshotDto
{
    public string ExtraId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

internal sealed class StatusHistoryDto
{
    public OrderStatus Status { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public string? Reason { get; set; }
}
