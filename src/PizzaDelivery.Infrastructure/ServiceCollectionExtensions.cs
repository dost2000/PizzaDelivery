using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Repositories;
using PizzaDelivery.Core.Services;
using PizzaDelivery.Infrastructure.Persistence;

namespace PizzaDelivery.Infrastructure;

/// <summary>Where the JSON files of this instance live (shown in the UI).</summary>
public sealed record PizzaDeliveryOptions(string DataPath);

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers repositories (menu.json, orders.json, inventory.json in <paramref name="dataPath"/>)
    /// and all Core services as singletons. The repositories keep one in-memory instance per order,
    /// so every service and every screen must share the same objects.
    /// </summary>
    public static IServiceCollection AddPizzaDelivery(this IServiceCollection services, string dataPath)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataPath);
        var directory = Path.GetFullPath(dataPath);

        services.AddSingleton(new PizzaDeliveryOptions(directory));
        services.TryAddSingleton(TimeProvider.System); // tests may register a fixed clock first
        services.AddSingleton(_ => DiscountRuleCatalog.CreateDefault());

        services.AddSingleton<IMenuRepository>(_ => new JsonMenuRepository(Path.Combine(directory, "menu.json")));
        services.AddSingleton<IOrderRepository>(_ => new JsonOrderRepository(Path.Combine(directory, "orders.json")));
        services.AddSingleton<IInventoryRepository>(
            _ => new JsonInventoryRepository(Path.Combine(directory, "inventory.json")));

        services.TryAddSingleton(DeliveryTariff.Default); // tests may register their own tariff first
        services.AddSingleton(sp => new DeliveryService(
            sp.GetRequiredService<IMenuRepository>(),
            sp.GetRequiredService<DeliveryTariff>()));
        services.AddSingleton<CartService>();
        services.AddSingleton<DiscountService>();
        services.AddSingleton<PricingService>();
        services.AddSingleton<InventoryService>();
        services.AddSingleton<IStatusTransitionHook, InventoryStatusHook>();
        services.AddSingleton(sp => new OrderStatusService(
            sp.GetRequiredService<TimeProvider>(),
            sp.GetServices<IStatusTransitionHook>()));
        services.AddSingleton(sp => new OrderQueryService(sp.GetRequiredService<IOrderRepository>()));
        services.AddSingleton(sp => new ReportService(
            sp.GetRequiredService<IOrderRepository>(),
            sp.GetRequiredService<PricingService>()));
        services.AddSingleton(sp => new OrderNumberGenerator(
            sp.GetRequiredService<IOrderRepository>(),
            sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<OrderAutoSaver>();

        return services;
    }

    /// <summary>
    /// Loads the JSON files now (so broken data fails at start-up, not on the first screen)
    /// and turns on saving after every status change.
    /// </summary>
    public static IServiceProvider StartPizzaDelivery(this IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        provider.GetRequiredService<IMenuRepository>();
        provider.GetRequiredService<OrderAutoSaver>(); // also creates OrderStatusService, inventory and orders
        return provider;
    }
}
