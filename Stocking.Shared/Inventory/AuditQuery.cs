namespace Stocking.Shared.Inventory;

public sealed record AuditQuery(
    int Page = 1,
    int PageSize = 20);
