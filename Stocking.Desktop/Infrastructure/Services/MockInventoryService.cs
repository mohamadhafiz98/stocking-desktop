using Microsoft.Extensions.Options;
using Stocking.Desktop.Infrastructure.Configuration;
using Stocking.Shared.Inventory;

namespace Stocking.Desktop.Infrastructure.Services;

public sealed class MockInventoryService : IInventoryService
{
    private readonly int _lowStockThreshold;
    private readonly IUserSession _session;
    private readonly object _sync = new();
    private readonly List<InventoryItem> _items;
    private readonly Dictionary<Guid, List<StockAuditEntry>> _auditByItem;

    public MockInventoryService(IOptions<AppSettings> settings, IUserSession session)
    {
        _lowStockThreshold = settings.Value.Inventory.LowStockThreshold;
        _session = session;
        var count = Math.Max(100, settings.Value.Inventory.MockItemCount);
        (_items, _auditByItem) = BuildDataset(count);
    }

    public Task<PagedResult<InventoryItem>> GetInventoryAsync(InventoryQuery query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var search = query.Search?.Trim();
        var filtered = _items.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(i =>
                i.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                i.Sku.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (query.LowStockOnly)
        {
            filtered = filtered.Where(i => i.Quantity <= _lowStockThreshold);
        }

        var ordered = filtered
            .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(i => i.Sku, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Max(1, query.PageSize);
        var skip = (page - 1) * pageSize;

        var pageItems = ordered
            .Skip(skip)
            .Take(pageSize)
            .Select(CloneItem)
            .ToList();

        var result = new PagedResult<InventoryItem>(pageItems, page, pageSize, ordered.Count);
        return Task.FromResult(result);
    }

    public Task<InventoryItem?> GetItemByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var item = _items.FirstOrDefault(x => x.Id == id);
        return Task.FromResult(item is null ? null : CloneItem(item));
    }

    public Task<PagedResult<StockAuditEntry>> GetAuditAsync(Guid itemId, AuditQuery query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_auditByItem.TryGetValue(itemId, out var entries))
        {
            return Task.FromResult(new PagedResult<StockAuditEntry>(Array.Empty<StockAuditEntry>(), 1, query.PageSize, 0));
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Max(1, query.PageSize);
        var skip = (page - 1) * pageSize;

        var pageItems = entries
            .Skip(skip)
            .Take(pageSize)
            .ToList();

        return Task.FromResult(new PagedResult<StockAuditEntry>(pageItems, page, pageSize, entries.Count));
    }

    public Task<InventoryItem> CreateItemAsync(AddInventoryItemRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Sku) ||
            string.IsNullOrWhiteSpace(request.Location) ||
            string.IsNullOrWhiteSpace(request.Category))
        {
            throw new InvalidOperationException("Required fields are missing.");
        }

        if (request.Quantity < 0)
        {
            throw new InvalidOperationException("Quantity must be non-negative.");
        }

        lock (_sync)
        {
            if (_items.Any(i => string.Equals(i.Sku, request.Sku, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("SKU already exists.");
            }

            var item = new InventoryItem
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                Sku = request.Sku.Trim().ToUpperInvariant(),
                Quantity = request.Quantity,
                Location = request.Location.Trim(),
                Status = "Active",
                Category = request.Category.Trim(),
                Description = request.Description?.Trim(),
                RowVersion = BitConverter.GetBytes(DateTime.UtcNow.Ticks)
            };

            _items.Add(item);
            _auditByItem[item.Id] = new List<StockAuditEntry>();

            return Task.FromResult(CloneItem(item));
        }
    }

    public Task<InventoryItem> UpdateStockAsync(Guid itemId, UpdateStockRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.NewQuantity < 0)
        {
            throw new InvalidOperationException("New quantity must be non-negative.");
        }

        lock (_sync)
        {
            var item = _items.FirstOrDefault(i => i.Id == itemId);
            if (item is null)
            {
                throw new InvalidOperationException("Item not found.");
            }

            if (!item.RowVersion.SequenceEqual(request.RowVersion))
            {
                throw new InventoryConflictException("This item was updated by someone else. Refresh and re-apply your change.");
            }

            var oldQuantity = item.Quantity;
            item.Quantity = request.NewQuantity;
            item.RowVersion = BitConverter.GetBytes(DateTime.UtcNow.Ticks);

            if (!_auditByItem.TryGetValue(item.Id, out var audits))
            {
                audits = new List<StockAuditEntry>();
                _auditByItem[item.Id] = audits;
            }

            var changedBy = string.IsNullOrWhiteSpace(request.ChangedBy)
                ? _session.UserName ?? "Unknown"
                : request.ChangedBy;

            audits.Insert(0, new StockAuditEntry(
                ChangedBy: changedBy,
                ChangedAt: request.ChangedAtUtc,
                OldQuantity: oldQuantity,
                NewQuantity: request.NewQuantity));

            return Task.FromResult(CloneItem(item));
        }
    }

    private static (List<InventoryItem> Items, Dictionary<Guid, List<StockAuditEntry>> AuditByItem) BuildDataset(int count)
    {
        var categories = new[] { "Beverages", "Snacks", "Dairy", "Frozen", "Household", "Personal Care" };
        var locations = new[] { "Aisle A1", "Aisle B2", "Aisle C3", "Backroom", "Warehouse W1", "Warehouse W2" };
        var statuses = new[] { "Active", "Active", "Active", "Inactive" };
        var users = new[] { "Admin", "Manager", "Supervisor" };

        var random = new Random(42);
        var items = new List<InventoryItem>(count);
        var auditByItem = new Dictionary<Guid, List<StockAuditEntry>>(count);

        for (var i = 1; i <= count; i++)
        {
            var id = Guid.NewGuid();
            var quantity = random.Next(0, 250);
            var item = new InventoryItem
            {
                Id = id,
                Name = $"Item {i:00000}",
                Sku = $"SKU-{100000 + i}",
                Quantity = quantity,
                Location = locations[random.Next(locations.Length)],
                Status = statuses[random.Next(statuses.Length)],
                Category = categories[random.Next(categories.Length)],
                Description = $"Generated dataset item #{i}.",
                RowVersion = BitConverter.GetBytes(i)
            };

            items.Add(item);

            var audits = new List<StockAuditEntry>();
            var auditCount = random.Next(2, 8);
            var current = quantity;
            for (var j = 0; j < auditCount; j++)
            {
                var change = random.Next(-20, 35);
                var oldQty = Math.Max(0, current - change);
                var newQty = Math.Max(0, oldQty + change);
                audits.Add(new StockAuditEntry(
                    ChangedBy: users[random.Next(users.Length)],
                    ChangedAt: DateTimeOffset.UtcNow.AddDays(-(auditCount - j)).AddMinutes(random.Next(0, 1440)),
                    OldQuantity: oldQty,
                    NewQuantity: newQty));
                current = newQty;
            }

            audits.Reverse();
            auditByItem[id] = audits;
        }

        return (items, auditByItem);
    }

    private static InventoryItem CloneItem(InventoryItem item)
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
