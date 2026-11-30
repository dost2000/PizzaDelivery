using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Repositories;

namespace PizzaDelivery.Infrastructure.Persistence;

/// <summary>Loads menu.json; if it does not exist, writes the default menu first.</summary>
public sealed class JsonMenuRepository : IMenuRepository
{
    private readonly string _filePath;
    private readonly List<MenuItem> _items;
    private readonly List<Extra> _extras;
    private readonly List<DeliveryZone> _zones;
    private readonly object _sync = new();

    public JsonMenuRepository(string filePath)
    {
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));

        var document = JsonFileStore.Read<MenuDocument>(filePath);
        if (document is null)
        {
            document = DefaultMenu.Create();
            JsonFileStore.Write(filePath, document);
        }

        try
        {
            _items = (document.Items ?? []).Select(MenuMapper.ToDomain).ToList();
            _extras = (document.Extras ?? []).Select(MenuMapper.ToDomain).ToList();
            _zones = (document.Zones ?? []).Select(MenuMapper.ToDomain).ToList();
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException($"«{filePath}» файлындағы мәзір деректері қате: {ex.Message}", ex);
        }
    }

    public IReadOnlyList<MenuItem> GetMenuItems()
    {
        lock (_sync)
        {
            return _items.ToList().AsReadOnly();
        }
    }

    public IReadOnlyList<Extra> GetExtras()
    {
        lock (_sync)
        {
            return _extras.ToList().AsReadOnly();
        }
    }

    public IReadOnlyList<DeliveryZone> GetZones()
    {
        lock (_sync)
        {
            return _zones.ToList().AsReadOnly();
        }
    }

    public MenuItem? FindMenuItem(string id)
    {
        lock (_sync)
        {
            return _items.Find(i => i.Id == id);
        }
    }

    public Extra? FindExtra(string id)
    {
        lock (_sync)
        {
            return _extras.Find(e => e.Id == id);
        }
    }

    public DeliveryZone? FindZone(string id)
    {
        lock (_sync)
        {
            return _zones.Find(z => z.Id == id);
        }
    }

    public void SaveMenuItem(MenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_sync)
        {
            Upsert(_items, item, i => i.Id == item.Id);
            Persist();
        }
    }

    public void SaveExtra(Extra extra)
    {
        ArgumentNullException.ThrowIfNull(extra);
        lock (_sync)
        {
            Upsert(_extras, extra, e => e.Id == extra.Id);
            Persist();
        }
    }

    private static void Upsert<T>(List<T> list, T value, Predicate<T> sameId)
    {
        var index = list.FindIndex(sameId);
        if (index >= 0)
        {
            list[index] = value;
        }
        else
        {
            list.Add(value);
        }
    }

    private void Persist() => JsonFileStore.Write(_filePath, MenuMapper.ToDto(_items, _extras, _zones));
}
