using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Web.Services;

public sealed record StatusFeedEntry(
    long Id,
    string OrderNumber, OrderStatus OldStatus, OrderStatus NewStatus, DateTimeOffset ChangedAt, string? Reason);

/// <summary>
/// Listens to <see cref="OrderStatusService.StatusChanged"/> and keeps the latest changes
/// for the list at the top of every page. Singleton: all browser tabs see the same feed.
/// </summary>
public sealed class StatusFeed : IDisposable
{
    public const int Capacity = 8;

    private readonly OrderStatusService _statusService;
    private readonly List<StatusFeedEntry> _entries = [];
    private readonly object _sync = new();
    private long _nextId;

    public StatusFeed(OrderStatusService statusService)
    {
        _statusService = statusService ?? throw new ArgumentNullException(nameof(statusService));
        _statusService.StatusChanged += OnStatusChanged;
    }

    /// <summary>Raised after a new entry is added. Handlers run on the thread that changed the status.</summary>
    public event Action? Changed;

    /// <summary>Newest first.</summary>
    public IReadOnlyList<StatusFeedEntry> Recent
    {
        get
        {
            lock (_sync)
            {
                return _entries.ToList().AsReadOnly();
            }
        }
    }

    public void Dispose() => _statusService.StatusChanged -= OnStatusChanged;

    private void OnStatusChanged(object? sender, OrderStatusChangedEventArgs e)
    {
        lock (_sync)
        {
            _entries.Insert(0, new StatusFeedEntry(++_nextId, e.OrderNumber, e.OldStatus, e.NewStatus, e.ChangedAt, e.Reason));
            if (_entries.Count > Capacity)
            {
                _entries.RemoveRange(Capacity, _entries.Count - Capacity);
            }
        }

        Changed?.Invoke();
    }
}
