using Stocking.Shared.Inventory;

namespace Stocking.Desktop.Infrastructure.Services;

public interface IInventoryEditContext
{
    void SetForUpdate(InventoryItem item);

    InventoryItem? ConsumeForUpdate();
}
