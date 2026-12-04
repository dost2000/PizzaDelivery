using Microsoft.Extensions.DependencyInjection;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Repositories;
using PizzaDelivery.Core.Services;
using PizzaDelivery.Infrastructure;
using PizzaDelivery.Infrastructure.Persistence;

namespace PizzaDelivery.Tests;

/// <summary>Shared DI registration and data folder used by both the console and the web app.</summary>
public sealed class InfrastructureTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    private ServiceProvider Build() =>
        new ServiceCollection()
            .AddSingleton<TimeProvider>(new FixedTimeProvider(Now))
            .AddPizzaDelivery(_dir.Path)
            .BuildServiceProvider();

    [Fact]
    public void AddPizzaDelivery_ResolvesEveryService_AsSingleton()
    {
        using var provider = Build();
        provider.StartPizzaDelivery();

        Type[] services =
        [
            typeof(IMenuRepository), typeof(IOrderRepository), typeof(IInventoryRepository),
            typeof(CartService), typeof(DiscountService), typeof(PricingService), typeof(InventoryService),
            typeof(OrderStatusService), typeof(OrderQueryService), typeof(ReportService),
            typeof(OrderNumberGenerator), typeof(OrderAutoSaver), typeof(PizzaDeliveryOptions),
            typeof(DeliveryService), typeof(DeliveryTariff),
        ];
        foreach (var type in services)
        {
            Assert.Same(provider.GetRequiredService(type), provider.GetRequiredService(type));
        }

        Assert.Equal(Path.GetFullPath(_dir.Path), provider.GetRequiredService<PizzaDeliveryOptions>().DataPath);
    }

    [Fact]
    public void StartPizzaDelivery_CreatesDefaultFiles_AndKeepsRegisteredClock()
    {
        using var provider = Build();
        provider.StartPizzaDelivery();

        Assert.True(File.Exists(_dir.File("menu.json")));
        Assert.True(File.Exists(_dir.File("inventory.json")));
        Assert.IsType<FixedTimeProvider>(provider.GetRequiredService<TimeProvider>());
        Assert.Equal("P-20261130-0001", provider.GetRequiredService<OrderNumberGenerator>().Next());
    }

    [Fact]
    public void StatusChange_IsSavedAutomatically_WhenStarted()
    {
        string number;
        using (var provider = Build())
        {
            provider.StartPizzaDelivery();
            var menu = provider.GetRequiredService<IMenuRepository>();
            var orders = provider.GetRequiredService<IOrderRepository>();
            var order = new Order(provider.GetRequiredService<OrderNumberGenerator>().Next(), Now, "Айгерім",
                "+77001234567", "Абай даңғылы, 1", provider.GetRequiredService<DeliveryService>().Quote(AlmatyDistricts.All[0].Center).ToSnapshot());
            order.AddLine(provider.GetRequiredService<CartService>()
                .CreateLine(menu.FindMenuItem("margherita")!, PizzaSize.Medium, [], 1));
            orders.Add(order);
            number = order.Number;

            provider.GetRequiredService<OrderStatusService>().ChangeStatus(order, OrderStatus.Cancelled, "тест");
        }

        // A second app instance (e.g. the web app after the console) reads the same files.
        Assert.Equal(OrderStatus.Cancelled,
            new JsonOrderRepository(_dir.File("orders.json")).GetByNumber(number)!.Status);
    }

    [Fact]
    public void Disposing_StopsAutoSaving()
    {
        var provider = Build();
        provider.StartPizzaDelivery();
        var status = provider.GetRequiredService<OrderStatusService>();
        provider.Dispose();

        // No subscriber is left: changing a status of an unsaved order does not try to save it.
        var order = TestOrders.Create();
        order.AddLine(1000m);
        status.ChangeStatus(order, OrderStatus.Cancelled);
        Assert.False(File.Exists(_dir.File("orders.json")));
    }

    [Fact]
    public void DataDirectory_RelativePath_IsResolvedAgainstSolutionRoot()
    {
        // <root>/PizzaDelivery.sln and an app started from <root>/src/PizzaDelivery.Web/bin/Debug
        Directory.CreateDirectory(_dir.Path);
        File.WriteAllText(_dir.File(DataDirectory.SolutionFileName), "");
        var binFolder = Directory.CreateDirectory(Path.Combine(_dir.Path, "src", "PizzaDelivery.Web", "bin", "Debug")).FullName;
        var root = Path.GetFullPath(_dir.Path);

        Assert.Equal(root, DataDirectory.FindSolutionRoot(binFolder));
        Assert.Equal(Path.Combine(root, "data"), DataDirectory.Resolve(null, [binFolder]));
        Assert.Equal(Path.Combine(root, "data"), DataDirectory.Resolve("  ", [binFolder]));
        Assert.Equal(Path.Combine(root, "other", "data"), DataDirectory.Resolve(Path.Combine("other", "data"), [binFolder]));
    }

    [Fact]
    public void DataDirectory_AbsolutePath_IsUsedAsIs()
    {
        Assert.Equal(Path.GetFullPath(_dir.Path), DataDirectory.Resolve(_dir.Path));
        Assert.Null(DataDirectory.FindSolutionRoot(Path.GetTempPath()));
    }

    [Theory]
    [InlineData("4500", "4 500 ₸")]
    [InlineData("0", "0 ₸")]
    [InlineData("1234567.5", "1 234 567,5 ₸")]
    public void Money_IsFormattedForOperator(string amount, string expected) =>
        Assert.Equal(expected, DisplayFormat.Money(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void ErrorText_RemovesParameterNameFromArgumentErrors()
    {
        var ex = new ArgumentOutOfRangeException("quantity", 0, OrderLine.QuantityMustBePositiveMessage);

        Assert.Equal(OrderLine.QuantityMustBePositiveMessage, DisplayFormat.ErrorText(ex));
    }
}
