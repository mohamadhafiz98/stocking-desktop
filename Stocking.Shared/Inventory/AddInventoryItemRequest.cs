namespace Stocking.Shared.Inventory;

public sealed record AddInventoryItemRequest(
    string Name,
    string Sku,
    int Quantity,
    string Location,
    string Category,
    string? Description);
