using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Infrastructure.Persistence;

internal static class OrderMapper
{
    public static OrderDto ToDto(Order order) => new()
    {
        Number = order.Number,
        CreatedAt = order.CreatedAt,
        CustomerName = order.CustomerName,
        Phone = order.Phone,
        Address = order.AddressSnapshot,
        Zone = new ZoneSnapshotDto
        {
            ZoneId = order.ZoneSnapshot.ZoneId,
            Name = order.ZoneSnapshot.Name,
            Fee = order.ZoneSnapshot.Fee,
            FreeDeliveryThreshold = order.ZoneSnapshot.FreeDeliveryThreshold,
            Route = order.ZoneSnapshot.Route is { } route
                ? new DeliveryRouteDto
                {
                    BranchAddress = route.BranchAddress,
                    FromLatitude = route.From.Latitude,
                    FromLongitude = route.From.Longitude,
                    ToLatitude = route.To.Latitude,
                    ToLongitude = route.To.Longitude,
                    DistanceKm = route.DistanceKm,
                    EstimatedMinutes = route.EstimatedMinutes,
                }
                : null,
        },
        Status = order.Status,
        AppliedDiscountCode = order.AppliedDiscountCode,
        Lines = order.Lines.Select(l => new OrderLineDto
        {
            Id = l.Id,
            MenuItemId = l.MenuItemId,
            ItemName = l.ItemNameSnapshot,
            Size = l.Size,
            UnitPrice = l.UnitPriceSnapshot,
            Quantity = l.Quantity,
            Extras = l.Extras
                .Select(e => new ExtraSnapshotDto { ExtraId = e.ExtraId, Name = e.Name, Price = e.Price })
                .ToList(),
        }).ToList(),
        History = order.History
            .Select(h => new StatusHistoryDto { Status = h.Status, ChangedAt = h.ChangedAt, Reason = h.Reason })
            .ToList(),
    };

    public static Order ToDomain(OrderDto dto)
    {
        var zone = dto.Zone ?? throw new ArgumentException("Жеткізу аймағы көрсетілмеген.");

        return Order.Restore(
            dto.Number,
            dto.CreatedAt,
            dto.CustomerName,
            dto.Phone,
            dto.Address,
            new ZoneSnapshot(zone.ZoneId, zone.Name, zone.Fee, zone.FreeDeliveryThreshold,
                zone.Route is { } r
                    ? new DeliveryRoute(r.BranchAddress, new GeoPoint(r.FromLatitude, r.FromLongitude),
                        new GeoPoint(r.ToLatitude, r.ToLongitude), r.DistanceKm, r.EstimatedMinutes)
                    : null),
            dto.Status,
            dto.AppliedDiscountCode,
            (dto.Lines ?? []).Select(l => OrderLine.Restore(
                l.Id,
                l.MenuItemId,
                l.ItemName,
                l.Size,
                l.UnitPrice,
                (l.Extras ?? []).Select(e => new ExtraSnapshot(e.ExtraId, e.Name, e.Price)),
                l.Quantity)),
            (dto.History ?? []).Select(h => new StatusHistoryEntry(h.Status, h.ChangedAt, h.Reason)));
    }
}

internal static class InventoryMapper
{
    public static InventoryDocument ToDto(Inventory inventory) => new()
    {
        Ingredients = inventory.Ingredients.Select(i => new IngredientStockDto
        {
            Id = i.Id,
            Name = i.Name,
            Unit = i.Unit,
            Stock = inventory.GetStock(i.Id),
        }).ToList(),
        Reservations = inventory.Reservations.ToDictionary(
            r => r.Key,
            r => r.Value.ToDictionary(a => a.Key, a => a.Value)),
    };

    public static Inventory ToDomain(InventoryDocument dto)
    {
        var ingredients = dto.Ingredients ?? [];
        return new Inventory(
            ingredients.Select(i => new Ingredient(i.Id, i.Name, i.Unit)),
            ingredients.ToDictionary(i => i.Id, i => i.Stock),
            (dto.Reservations ?? new()).ToDictionary(
                r => r.Key,
                r => (IReadOnlyDictionary<string, decimal>)(r.Value ?? new())));
    }
}

internal static class MenuMapper
{
    public static MenuDocument ToDto(
        IEnumerable<MenuItem> items, IEnumerable<Extra> extras, IEnumerable<Branch> branches) => new()
    {
        Items = items.Select(i => new MenuItemDto
        {
            Id = i.Id,
            Name = i.Name,
            Category = i.Category,
            Prices = i.Prices.ToDictionary(p => p.Key, p => p.Value),
            AllowedExtraIds = i.AllowedExtraIds.ToList(),
            Recipe = i.Recipe.ToDictionary(r => r.Key, r => r.Value),
            IsAvailable = i.IsAvailable,
        }).ToList(),
        Extras = extras.Select(e => new ExtraDto
        {
            Id = e.Id,
            Name = e.Name,
            Price = e.Price,
            Ingredients = e.Ingredients.ToDictionary(i => i.Key, i => i.Value),
        }).ToList(),
        Branches = branches.Select(b => new BranchDto
        {
            Id = b.Id,
            Name = b.Name,
            Address = b.Address,
            Latitude = b.Location.Latitude,
            Longitude = b.Location.Longitude,
        }).ToList(),
    };

    public static MenuItem ToDomain(MenuItemDto dto) =>
        new(dto.Id, dto.Name, dto.Category, dto.Prices ?? new Dictionary<PizzaSize, decimal>(),
            dto.AllowedExtraIds, dto.Recipe, dto.IsAvailable);

    public static Extra ToDomain(ExtraDto dto) => new(dto.Id, dto.Name, dto.Price, dto.Ingredients);

    public static Branch ToDomain(BranchDto dto) =>
        new(dto.Id, dto.Name, dto.Address, new GeoPoint(dto.Latitude, dto.Longitude));
}
