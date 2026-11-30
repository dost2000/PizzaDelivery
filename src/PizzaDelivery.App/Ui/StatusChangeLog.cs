using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.App.Ui;

/// <summary>Prints "[08:55] P-20261130-0003: Жаңа → Дайындалуда" for every status change.</summary>
internal sealed class StatusChangeLog : IDisposable
{
    private readonly OrderStatusService _statusService;

    public StatusChangeLog(OrderStatusService statusService)
    {
        _statusService = statusService;
        _statusService.StatusChanged += OnStatusChanged;
    }

    public void Dispose() => _statusService.StatusChanged -= OnStatusChanged;

    private static void OnStatusChanged(object? sender, OrderStatusChangedEventArgs e)
    {
        var reason = e.Reason is null ? string.Empty : $" ({e.Reason})";
        ConsoleOutput.Log(
            $"[{e.ChangedAt.ToLocalTime():HH:mm}] {e.OrderNumber}: {e.OldStatus.ToKazakh()} → {e.NewStatus.ToKazakh()}{reason}");
    }
}
