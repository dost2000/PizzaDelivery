using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Infrastructure;

/// <summary>An Almaty district with an approximate centre point.</summary>
public sealed record CityDistrict(string Id, string Name, GeoPoint Center);

/// <summary>
/// The eight districts of Almaty. Used to pick a delivery point quickly
/// (console: the only way; web: a shortcut before clicking the exact point on the map).
/// </summary>
public static class AlmatyDistricts
{
    /// <summary>Map centre for the whole city.</summary>
    public static GeoPoint CityCenter { get; } = new(43.2380m, 76.9120m);

    public static IReadOnlyList<CityDistrict> All { get; } = new List<CityDistrict>
    {
        new("almaly", "Алмалы ауданы", new GeoPoint(43.2550m, 76.9150m)),
        new("bostandyk", "Бостандық ауданы", new GeoPoint(43.2150m, 76.9050m)),
        new("medeu", "Медеу ауданы", new GeoPoint(43.2500m, 76.9750m)),
        new("auezov", "Әуезов ауданы", new GeoPoint(43.2270m, 76.8500m)),
        new("zhetysu", "Жетісу ауданы", new GeoPoint(43.3000m, 76.9300m)),
        new("turksib", "Түрксіб ауданы", new GeoPoint(43.3350m, 76.9650m)),
        new("alatau", "Алатау ауданы", new GeoPoint(43.2900m, 76.8200m)),
        new("nauryzbay", "Наурызбай ауданы", new GeoPoint(43.1900m, 76.8000m)),
    }.AsReadOnly();

    public static CityDistrict? Find(string? id) => All.FirstOrDefault(d => d.Id == id);
}
