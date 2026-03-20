namespace Stocking.Shared.Inventory;

public sealed record UpdateStockRequest(
    int NewQuantity,
    byte[] RowVersion,
    string? Reason,
    string ChangedBy,
    DateTimeOffset ChangedAtUtc,
    int OldQuantity);
