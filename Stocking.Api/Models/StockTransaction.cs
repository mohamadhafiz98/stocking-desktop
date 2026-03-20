namespace Stocking.Api.Models;

public sealed class StockTransaction
{
    public long Id { get; set; }
    public Guid InventoryItemId { get; set; }
    public string ChangedBy { get; set; } = string.Empty;
    public DateTime ChangedAtUtc { get; set; }
    public int OldQuantity { get; set; }
    public int NewQuantity { get; set; }
    public string? Reason { get; set; }

    public InventoryItemEntity InventoryItem { get; set; } = null!;
}
