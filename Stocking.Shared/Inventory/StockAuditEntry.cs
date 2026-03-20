namespace Stocking.Shared.Inventory;

public sealed record StockAuditEntry(
    string ChangedBy,
    DateTimeOffset ChangedAt,
    int OldQuantity,
    int NewQuantity);

