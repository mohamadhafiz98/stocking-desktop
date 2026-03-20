namespace Stocking.Shared.Inventory;

public sealed class InventoryItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Location { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Used for optimistic concurrency (RowVersion/Timestamp).
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

