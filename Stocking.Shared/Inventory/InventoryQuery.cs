namespace Stocking.Shared.Inventory;

public sealed record InventoryQuery(
    string? Search = null,
    int Page = 1,
    int PageSize = 50,
    bool LowStockOnly = false);
