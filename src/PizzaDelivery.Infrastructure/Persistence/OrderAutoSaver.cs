using PizzaDelivery.Core.Repositories;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Infrastructure.Persistence;

/// <summary>Saves the order after every status change. Dispose to unsubscribe.</summary>
public sealed class OrderAutoSaver : IDisposable
{
    private readonly OrderStatusService _statusService;
    private readonly IOrderRepository _orders;

    public OrderAutoSaver(OrderStatusService statusService, IOrderRepository orders)
    {
        _statusService = statusService ?? throw new ArgumentNullException(nameof(statusService));
        _orders = orders ?? throw new ArgumentNullException(nameof(orders));
        _statusService.StatusChanged += OnStatusChanged;
    }

    public void Dispose() => _statusService.StatusChanged -= OnStatusChanged;

    private void OnStatusChanged(object? sender, OrderStatusChangedEventArgs e)
    {
        var order = _orders.GetByNumber(e.OrderNumber)
                    ?? throw new InvalidOperationException(
                        $"«{e.OrderNumber}» тапсырысы репозиторийде жоқ, оны сақтау мүмкін емес.");
        _orders.Update(order);
    }
}
