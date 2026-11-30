using System.Globalization;
using PizzaDelivery.Core.Repositories;

namespace PizzaDelivery.Core.Services;

/// <summary>
/// Generates numbers like "P-20261130-0001". Continues from the largest number of the current
/// (local) day found in the repository, so numbers do not repeat after a restart.
/// </summary>
public sealed class OrderNumberGenerator(IOrderRepository orders, TimeProvider? timeProvider = null)
{
    private readonly IOrderRepository _orders = orders ?? throw new ArgumentNullException(nameof(orders));
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public string Next()
    {
        var prefix = $"P-{_timeProvider.GetLocalNow():yyyyMMdd}-";

        var max = _orders.GetAll()
            .Select(o => o.Number)
            .Where(n => n.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(n => int.TryParse(n.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var seq) ? seq : 0)
            .DefaultIfEmpty(0)
            .Max();

        return prefix + (max + 1).ToString("D4", CultureInfo.InvariantCulture);
    }
}
