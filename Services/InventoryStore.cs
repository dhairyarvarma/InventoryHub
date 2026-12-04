using InventoryHub.Models;

namespace InventoryHub.Services;

public sealed class InventoryStore
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, InventoryItem> _items = new();

    public InventoryStore()
    {
        AddSeed("SKU-1001", "Wireless Mouse", 42, 24.99m);
        AddSeed("SKU-1002", "USB-C Hub", 18, 49.50m);
        AddSeed("SKU-1003", "Mechanical Keyboard", 12, 89.00m);
        AddSeed("SKU-1004", "Laptop Stand", 7, 36.75m);
        AddSeed("SKU-1005", "1080p Webcam", 0, 59.99m);
    }

    public PageResult<InventoryItem> Search(string? search, int page, int pageSize)
    {
        InventoryItem[] snapshot;
        lock (_gate) snapshot = _items.Values.ToArray();

        var query = snapshot.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.Sku.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = query.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        return new PageResult<InventoryItem>(ordered.Skip((page - 1) * pageSize).Take(pageSize).ToArray(),
            ordered.Length, page, pageSize);
    }

    public InventoryItem? Get(Guid id)
    {
        lock (_gate) return _items.GetValueOrDefault(id);
    }

    public InventoryItem? Create(InventoryItemRequest request)
    {
        lock (_gate)
        {
            if (_items.Values.Any(item => string.Equals(item.Sku, request.Sku.Trim(), StringComparison.OrdinalIgnoreCase)))
                return null;

            var item = new InventoryItem(Guid.NewGuid(), request.Sku.Trim(), request.Name.Trim(), request.Quantity,
                request.UnitPrice, DateTimeOffset.UtcNow);
            _items.Add(item.Id, item);
            return item;
        }
    }

    public UpdateResult Update(Guid id, InventoryItemRequest request)
    {
        lock (_gate)
        {
            if (!_items.ContainsKey(id)) return UpdateResult.NotFound;
            if (_items.Values.Any(item => item.Id != id &&
                string.Equals(item.Sku, request.Sku.Trim(), StringComparison.OrdinalIgnoreCase)))
                return UpdateResult.SkuConflict;

            _items[id] = _items[id] with
            {
                Sku = request.Sku.Trim(), Name = request.Name.Trim(), Quantity = request.Quantity,
                UnitPrice = request.UnitPrice, UpdatedAt = DateTimeOffset.UtcNow
            };
            return UpdateResult.Updated;
        }
    }

    public bool Delete(Guid id)
    {
        lock (_gate) return _items.Remove(id);
    }

    private void AddSeed(string sku, string name, int quantity, decimal unitPrice)
    {
        var item = new InventoryItem(Guid.NewGuid(), sku, name, quantity, unitPrice, DateTimeOffset.UtcNow);
        _items.Add(item.Id, item);
    }
}

public enum UpdateResult { Updated, NotFound, SkuConflict }
