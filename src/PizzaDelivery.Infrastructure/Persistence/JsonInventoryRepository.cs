using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Repositories;

namespace PizzaDelivery.Infrastructure.Persistence;

/// <summary>Loads inventory.json once (creates the default stock if missing); Save rewrites it atomically.</summary>
public sealed class JsonInventoryRepository : IInventoryRepository
{
    private readonly string _filePath;
    private readonly Inventory _inventory;

    public JsonInventoryRepository(string filePath)
    {
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));

        var document = JsonFileStore.Read<InventoryDocument>(filePath);
        if (document is null)
        {
            document = DefaultInventory.Create();
            JsonFileStore.Write(filePath, document);
        }

        try
        {
            _inventory = InventoryMapper.ToDomain(document);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException($"«{filePath}» файлындағы қор деректері қате: {ex.Message}", ex);
        }
    }

    public Inventory Get() => _inventory;

    public void Save(Inventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        JsonFileStore.Write(_filePath, InventoryMapper.ToDto(inventory));
    }
}
