using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Repositories;

namespace PizzaDelivery.Infrastructure.Persistence;

/// <summary>
/// Loads orders.json once at start-up and keeps the domain objects in memory (one instance per order).
/// Every Add/Update rewrites the whole file atomically.
/// </summary>
public sealed class JsonOrderRepository : IOrderRepository
{
    private readonly string _filePath;
    private readonly List<Order> _orders = [];
    private readonly object _sync = new();

    public JsonOrderRepository(string filePath)
    {
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));

        var dtos = JsonFileStore.Read<List<OrderDto>>(filePath) ?? [];
        foreach (var dto in dtos)
        {
            Order order;
            try
            {
                order = OrderMapper.ToDomain(dto);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException(
                    $"«{filePath}» файлындағы «{dto.Number}» тапсырысының деректері қате: {ex.Message}", ex);
            }

            if (FindIndex(order.Number) >= 0)
            {
                throw new InvalidDataException($"«{filePath}» файлында «{order.Number}» нөмірі екі рет кездеседі.");
            }

            _orders.Add(order);
        }
    }

    public IReadOnlyList<Order> GetAll()
    {
        lock (_sync)
        {
            return _orders.ToList().AsReadOnly();
        }
    }

    public Order? GetByNumber(string number)
    {
        lock (_sync)
        {
            var index = FindIndex(number);
            return index >= 0 ? _orders[index] : null;
        }
    }

    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        lock (_sync)
        {
            if (FindIndex(order.Number) >= 0)
            {
                throw new InvalidOperationException($"«{order.Number}» нөмірлі тапсырыс бұрыннан бар.");
            }

            _orders.Add(order);
            try
            {
                Persist();
            }
            catch
            {
                _orders.RemoveAt(_orders.Count - 1);
                throw;
            }
        }
    }

    public void Update(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        lock (_sync)
        {
            var index = FindIndex(order.Number);
            if (index < 0)
            {
                throw new InvalidOperationException($"«{order.Number}» нөмірлі тапсырыс табылмады.");
            }

            _orders[index] = order;
            Persist();
        }
    }

    private int FindIndex(string number) =>
        _orders.FindIndex(o => string.Equals(o.Number, number?.Trim(), StringComparison.OrdinalIgnoreCase));

    private void Persist() => JsonFileStore.Write(_filePath, _orders.Select(OrderMapper.ToDto).ToList());
}
