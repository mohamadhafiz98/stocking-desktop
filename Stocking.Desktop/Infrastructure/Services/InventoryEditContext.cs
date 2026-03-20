using Stocking.Shared.Inventory;

namespace Stocking.Desktop.Infrastructure.Services;

public sealed class InventoryEditContext : IInventoryEditContext
{
    private readonly object _sync = new();
    private InventoryItem? _pendingUpdateItem;

    public void SetForUpdate(InventoryItem item)
    {
        lock (_sync)
        {
            _pendingUpdateItem = Clone(item);
        }
    }

    public InventoryItem? ConsumeForUpdate()
    {
        lock (_sync)
        {
            var item = _pendingUpdateItem;
            _pendingUpdateItem = null;
            return item is null ? null : Clone(item);
        }
    }

    private static InventoryItem Clone(InventoryItem item)
    {
        return new InventoryItem
        {
            Id = item.Id,
            Name = item.Name,
            Sku = item.Sku,
            Quantity = item.Quantity,
            Location = item.Location,
            Status = item.Status,
            Category = item.Category,
            Description = item.Description,
            RowVersion = item.RowVersion.ToArray()
        };
    }
}
