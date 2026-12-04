using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Core.Services;
using PizzaDelivery.Infrastructure;
using PizzaDelivery.Infrastructure.Persistence;

namespace PizzaDelivery.Tests;

public sealed class DeliveryServiceTests
{
    private static readonly GeoPoint Dostyk = new(43.2345m, 76.9575m);
    private static readonly GeoPoint Sairan = new(43.2440m, 76.8580m);

    private readonly InMemoryMenuRepository _menu = new()
    {
        Branches =
        {
            new Branch("dostyk", "Достық", "Алматы, Достық даңғылы, 85", Dostyk),
            new Branch("sairan", "Сайран", "Алматы, Төле би көшесі, 286", Sairan),
        },
    };

    [Fact]
    public void GeoPoint_Distance_IsGreatCircleKm()
    {
        Assert.Equal(0m, Dostyk.DistanceKmTo(Dostyk));
        Assert.Equal(111.19m, new GeoPoint(43m, 76.9m).DistanceKmTo(new GeoPoint(44m, 76.9m))); // 1° of latitude
        Assert.Equal(Dostyk.DistanceKmTo(Sairan), Sairan.DistanceKmTo(Dostyk));
    }

    [Theory]
    [InlineData(91, 0)]
    [InlineData(0, 181)]
    public void GeoPoint_RejectsImpossibleCoordinates(int latitude, int longitude) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new GeoPoint(latitude, longitude));

    [Fact]
    public void Quote_ChoosesNearestBranch()
    {
        var service = new DeliveryService(_menu);

        var nearDostyk = service.Quote(new GeoPoint(43.2400m, 76.9500m));
        var nearSairan = service.Quote(new GeoPoint(43.2300m, 76.8500m));

        Assert.Equal("dostyk", nearDostyk.Branch.Id);
        Assert.Equal("sairan", nearSairan.Branch.Id);
    }

    [Theory]
    [InlineData(0, 500)]      // only the base fee
    [InlineData(3.2, 1000)]   // 500 + 480 = 980 → rounded up to 1 000
    [InlineData(10, 2000)]    // 500 + 1 500
    public void Fee_IsBasePlusPerKm_RoundedUpTo50(double km, int expected) =>
        Assert.Equal(expected, DeliveryTariff.Default.CalculateFee((decimal)km));

    [Theory]
    [InlineData(0, 20)]     // kitchen only
    [InlineData(4, 30)]     // 20 + 9.6 → 29.6 → 30
    [InlineData(12.6, 55)]  // 20 + 30.24 → 50.24 → 55
    public void Minutes_AreKitchenPlusCourier_RoundedUpTo5(double km, int expected) =>
        Assert.Equal(expected, DeliveryTariff.Default.CalculateMinutes((decimal)km));

    [Fact]
    public void Quote_UsesRoadDistance_AndTariff()
    {
        var tariff = DeliveryTariff.Default with { RoadFactor = 1m };
        var service = new DeliveryService(_menu, tariff);
        var destination = new GeoPoint(43.2345m, 76.9900m); // east of Dostyk

        var quote = service.Quote(destination);

        var straight = Math.Round(Dostyk.DistanceKmTo(destination), 1, MidpointRounding.AwayFromZero);
        Assert.Equal(straight, quote.DistanceKm);
        Assert.Equal(tariff.CalculateFee(straight), quote.Fee);
        Assert.Equal(tariff.CalculateMinutes(straight), quote.EstimatedMinutes);
    }

    [Fact]
    public void Quote_TooFar_IsRefusedWithDomainException()
    {
        var service = new DeliveryService(_menu);
        var kapchagay = new GeoPoint(43.8800m, 77.0700m);

        var ex = Assert.Throws<DeliveryOutOfRangeException>(() => service.Quote(kapchagay));

        Assert.IsAssignableFrom<DomainException>(ex);
        Assert.True(ex.DistanceKm > 15m);
        Assert.Contains("жеткізу аймағынан тыс", ex.Message);
        Assert.Contains("ең көбі 15 км", ex.Message);
    }

    [Fact]
    public void QuoteAll_IsSortedByDistance_AndMarksOutOfRange()
    {
        var service = new DeliveryService(_menu, DeliveryTariff.Default with { MaxDistanceKm = 5m });

        var quotes = service.QuoteAll(new GeoPoint(43.2400m, 76.9500m));

        Assert.Equal(["dostyk", "sairan"], quotes.Select(q => q.Branch.Id));
        Assert.True(quotes[0].IsWithinRange);
        Assert.False(quotes[1].IsWithinRange);
    }

    [Fact]
    public void Quote_WithoutBranches_ExplainsWhy()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            new DeliveryService(new InMemoryMenuRepository()).Quote(Dostyk));

        Assert.Contains("филиал жоқ", ex.Message);
    }

    [Fact]
    public void Snapshot_CarriesRouteAndFee_AndPricingUsesIt()
    {
        var quote = new DeliveryService(_menu).Quote(new GeoPoint(43.2600m, 76.9300m));
        var snapshot = quote.ToSnapshot();

        Assert.Equal(quote.Branch.Id, snapshot.ZoneId);
        Assert.Equal(quote.Fee, snapshot.Fee);
        Assert.Equal(10_000m, snapshot.FreeDeliveryThreshold);
        Assert.Equal(quote.Branch.Location, snapshot.Route!.From);
        Assert.Equal(quote.Destination, snapshot.Route.To);
        Assert.Equal(quote.DistanceKm, snapshot.Route.DistanceKm);

        var pricing = new PricingService(DiscountRuleCatalog.CreateDefault());
        var order = TestOrders.Create(snapshot);
        order.AddLine(3000m);
        Assert.Equal(3000m + quote.Fee, pricing.Calculate(order).Total);
        order.AddLine(7000m);
        Assert.Equal(0m, pricing.Calculate(order).DeliveryFee); // free from 10 000 ₸
    }

    [Fact]
    public void EveryAlmatyDistrict_IsWithinRangeOfDefaultBranches()
    {
        using var dir = new TempDirectory();
        var service = new DeliveryService(new JsonMenuRepository(dir.File("menu.json")));

        Assert.All(AlmatyDistricts.All, d => Assert.True(service.QuoteAll(d.Center)[0].IsWithinRange, d.Name));
    }

    [Fact]
    public void OldMenuFile_WithoutBranches_GetsDefaultBranches()
    {
        using var dir = new TempDirectory();
        Directory.CreateDirectory(dir.Path);
        File.WriteAllText(dir.File("menu.json"), """
            { "items": [], "extras": [],
              "zones": [ { "id": "center", "name": "Орталық", "fee": 800, "estimatedMinutes": 30 } ] }
            """);

        var menu = new JsonMenuRepository(dir.File("menu.json"));

        Assert.Equal(4, menu.GetBranches().Count);
        Assert.Equal(4, new JsonMenuRepository(dir.File("menu.json")).GetBranches().Count); // saved to the file
    }
}
