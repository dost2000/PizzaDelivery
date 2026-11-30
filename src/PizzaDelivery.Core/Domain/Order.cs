using PizzaDelivery.Core.Exceptions;

namespace PizzaDelivery.Core.Domain;

/// <summary>
/// Aggregate root. Owns its lines (composition): lines are added, changed and removed
/// only through Order methods, and only while the order is New.
/// </summary>
public sealed class Order
{
    private readonly List<OrderLine> _lines = [];
    private readonly List<StatusHistoryEntry> _history = [];

    public Order(
        string number,
        DateTimeOffset createdAt,
        string customerName,
        string phone,
        string address,
        ZoneSnapshot zone)
    {
        Number = Guard.NotBlank(number, nameof(number));
        CreatedAt = createdAt;
        CustomerName = Guard.NotBlank(customerName, nameof(customerName));
        Phone = Guard.NotBlank(phone, nameof(phone));
        AddressSnapshot = Guard.NotBlank(address, nameof(address));
        ZoneSnapshot = zone ?? throw new ArgumentNullException(nameof(zone));

        Lines = _lines.AsReadOnly();
        History = _history.AsReadOnly();

        Status = OrderStatus.New;
        _history.Add(new StatusHistoryEntry(OrderStatus.New, createdAt, null));
    }

    /// <summary>Human-readable number, e.g. "P-20261130-0001".</summary>
    public string Number { get; }
    public DateTimeOffset CreatedAt { get; }
    public string CustomerName { get; }
    public string Phone { get; }
    public string AddressSnapshot { get; }
    public ZoneSnapshot ZoneSnapshot { get; }

    public IReadOnlyList<OrderLine> Lines { get; }
    public OrderStatus Status { get; private set; }

    public const string OneDiscountPerOrderMessage = "Бір тапсырысқа тек бір жеңілдік.";

    /// <summary>Changed only by DiscountService.</summary>
    public string? AppliedDiscountCode { get; private set; }

    public IReadOnlyList<StatusHistoryEntry> History { get; }

    public bool IsEditable => Status == OrderStatus.New;
    public bool IsActive => Status is not (OrderStatus.Delivered or OrderStatus.Cancelled);
    public decimal Subtotal => _lines.Sum(l => l.LineTotal);

    /// <summary>
    /// Rehydrates an order from storage. This is not a status change: it restores a state that
    /// OrderStatusService produced earlier. The status must match the last history entry.
    /// </summary>
    public static Order Restore(
        string number,
        DateTimeOffset createdAt,
        string customerName,
        string phone,
        string address,
        ZoneSnapshot zone,
        OrderStatus status,
        string? appliedDiscountCode,
        IEnumerable<OrderLine> lines,
        IEnumerable<StatusHistoryEntry> history)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(history);

        var order = new Order(number, createdAt, customerName, phone, address, zone);

        var historyList = history.ToList();
        if (historyList.Count == 0)
        {
            throw new ArgumentException("Күй тарихы бос болмауы тиіс.", nameof(history));
        }

        if (historyList.Exists(h => h is null || !Enum.IsDefined(h.Status)))
        {
            throw new ArgumentException("Күй тарихында қате жазба бар.", nameof(history));
        }

        if (!Enum.IsDefined(status) || historyList[^1].Status != status)
        {
            throw new ArgumentException("Тапсырыс күйі тарихтың соңғы жазбасымен сәйкес келмейді.", nameof(status));
        }

        order._history.Clear();
        order._history.AddRange(historyList);
        order.Status = status;
        order.AppliedDiscountCode = string.IsNullOrWhiteSpace(appliedDiscountCode) ? null : appliedDiscountCode.Trim();

        foreach (var line in lines)
        {
            ArgumentNullException.ThrowIfNull(line, nameof(lines));
            if (order._lines.Exists(l => l.Id == line.Id))
            {
                throw new ArgumentException($"Позиция Id екі рет кездеседі: {line.Id}.", nameof(lines));
            }

            order._lines.Add(line);
        }

        return order;
    }

    public OrderLine GetLine(Guid lineId) =>
        _lines.Find(l => l.Id == lineId) ?? throw new OrderLineNotFoundException(Number, lineId);

    public void AddLine(OrderLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        EnsureEditable();

        if (_lines.Exists(l => l.Id == line.Id))
        {
            throw new ArgumentException("Бұл позиция тапсырысқа қосылып қойған.", nameof(line));
        }

        _lines.Add(line);
    }

    public void RemoveLine(Guid lineId)
    {
        EnsureEditable();
        _lines.Remove(GetLine(lineId));
    }

    public void ChangeLineQuantity(Guid lineId, int quantity)
    {
        EnsureEditable();
        GetLine(lineId).ChangeQuantity(quantity);
    }

    /// <summary>Replaces the line's extras. Use CartService to build snapshots checked against the menu.</summary>
    public void ChangeLineExtras(Guid lineId, IEnumerable<ExtraSnapshot> extras)
    {
        EnsureEditable();
        GetLine(lineId).ReplaceExtras(extras);
    }

    /// <summary>An empty order cannot be confirmed (sent to the kitchen).</summary>
    public void EnsureCanBeConfirmed()
    {
        if (_lines.Count == 0)
        {
            throw new EmptyOrderException(Number);
        }
    }

    /// <summary>Called only by DiscountService, after it resolved and checked the rule.</summary>
    internal void SetDiscountCode(string code)
    {
        EnsureEditable();
        if (AppliedDiscountCode is not null)
        {
            throw new DiscountException(code, OneDiscountPerOrderMessage);
        }

        AppliedDiscountCode = Guard.NotBlank(code, nameof(code));
    }

    /// <returns>False if the order had no code.</returns>
    internal bool ClearDiscountCode()
    {
        EnsureEditable();
        var hadCode = AppliedDiscountCode is not null;
        AppliedDiscountCode = null;
        return hadCode;
    }

    /// <summary>
    /// Called only by the status service, which validates the transition.
    /// <paramref name="changedAt"/> defaults to now; pass it explicitly in tests.
    /// </summary>
    internal void SetStatus(OrderStatus status, string? reason, DateTimeOffset? changedAt = null)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Белгісіз тапсырыс күйі.");
        }

        Status = status;
        _history.Add(new StatusHistoryEntry(
            status,
            changedAt ?? DateTimeOffset.UtcNow,
            string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()));
    }

    internal void EnsureEditable()
    {
        if (!IsEditable)
        {
            throw new OrderLockedException(Status);
        }
    }
}
