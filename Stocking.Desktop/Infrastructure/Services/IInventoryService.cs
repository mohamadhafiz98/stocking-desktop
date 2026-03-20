using Stocking.Shared.Inventory;

namespace Stocking.Desktop.Infrastructure.Services;

public interface IInventoryService
{
    Task<PagedResult<InventoryItem>> GetInventoryAsync(InventoryQuery query, CancellationToken cancellationToken);

    Task<InventoryItem?> GetItemByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<StockAuditEntry>> GetAuditAsync(Guid itemId, AuditQuery query, CancellationToken cancellationToken);

    Task<InventoryItem> CreateItemAsync(AddInventoryItemRequest request, CancellationToken cancellationToken);

    Task<InventoryItem> UpdateStockAsync(Guid itemId, UpdateStockRequest request, CancellationToken cancellationToken);
}
