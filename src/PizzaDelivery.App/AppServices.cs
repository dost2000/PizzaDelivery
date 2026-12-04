using Microsoft.Extensions.DependencyInjection;
using PizzaDelivery.Core.Repositories;
using PizzaDelivery.Core.Services;
using PizzaDelivery.Infrastructure;

namespace PizzaDelivery.App;

/// <summary>
/// The services the console screens use, resolved from the shared DI registration
/// (<see cref="ServiceCollectionExtensions.AddPizzaDelivery"/>). Dispose to stop auto-saving.
/// </summary>
internal sealed class AppServices : IDisposable
{
    private readonly ServiceProvider _provider;

    private AppServices(ServiceProvider provider)
    {
        _provider = provider;
        Menu = provider.GetRequiredService<IMenuRepository>();
        Orders = provider.GetRequiredService<IOrderRepository>();
        Cart = provider.GetRequiredService<CartService>();
        Discounts = provider.GetRequiredService<DiscountService>();
        Pricing = provider.GetRequiredService<PricingService>();
        Status = provider.GetRequiredService<OrderStatusService>();
        Queries = provider.GetRequiredService<OrderQueryService>();
        Reports = provider.GetRequiredService<ReportService>();
        Inventory = provider.GetRequiredService<InventoryService>();
        Delivery = provider.GetRequiredService<DeliveryService>();
        Numbers = provider.GetRequiredService<OrderNumberGenerator>();
        Clock = provider.GetRequiredService<TimeProvider>();
        DataPath = provider.GetRequiredService<PizzaDeliveryOptions>().DataPath;
    }

    public IMenuRepository Menu { get; }
    public IOrderRepository Orders { get; }
    public CartService Cart { get; }
    public DiscountService Discounts { get; }
    public PricingService Pricing { get; }
    public OrderStatusService Status { get; }
    public OrderQueryService Queries { get; }
    public ReportService Reports { get; }
    public InventoryService Inventory { get; }
    public DeliveryService Delivery { get; }
    public OrderNumberGenerator Numbers { get; }
    public TimeProvider Clock { get; }
    public string DataPath { get; }

    public DateOnly Today => DateOnly.FromDateTime(Clock.GetLocalNow().DateTime);

    /// <summary>
    /// Loads menu.json, orders.json and inventory.json from <paramref name="dataDirectory"/>
    /// (menu and stock are created if missing) and turns on auto-saving of status changes.
    /// </summary>
    public static AppServices Create(string dataDirectory)
    {
        var provider = new ServiceCollection()
            .AddPizzaDelivery(dataDirectory)
            .BuildServiceProvider();
        try
        {
            provider.StartPizzaDelivery();
            return new AppServices(provider);
        }
        catch
        {
            provider.Dispose();
            throw;
        }
    }

    public void Dispose() => _provider.Dispose();
}
