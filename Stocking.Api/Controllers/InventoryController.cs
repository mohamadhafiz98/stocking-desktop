using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stocking.Api.Data;
using Stocking.Api.Models;
using Stocking.Shared.Inventory;

namespace Stocking.Api.Controllers;

[ApiController]
[Route("inventory")]
[Authorize]
public sealed class InventoryController : ControllerBase
{
    private const int DefaultLowStockThreshold = 10;
    private readonly AppDbContext _db;

    public InventoryController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<InventoryItem>>> List(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] bool lowStockOnly = false,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Max(1, pageSize);

        var query = _db.InventoryItems.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(i => i.Name.Contains(s) || i.Sku.Contains(s));
        }

        if (lowStockOnly)
        {
            query = query.Where(i => i.Quantity <= DefaultLowStockThreshold);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(i => i.Name)
            .ThenBy(i => i.Sku)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(i => ToDto(i))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<InventoryItem>(items, page, pageSize, totalCount));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InventoryItem>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await _db.InventoryItems.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        return Ok(ToDto(item));
    }

    [HttpPost]
    public async Task<ActionResult<InventoryItem>> Create([FromBody] AddInventoryItemRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Sku) ||
            string.IsNullOrWhiteSpace(request.Location) ||
            string.IsNullOrWhiteSpace(request.Category))
        {
            return BadRequest("Required fields are missing.");
        }

        if (request.Quantity < 0)
        {
            return BadRequest("Quantity must be non-negative.");
        }

        var sku = request.Sku.Trim();
        var exists = await _db.InventoryItems.AnyAsync(i => i.Sku == sku, cancellationToken);
        if (exists)
        {
            return Conflict("SKU already exists.");
        }

        var now = DateTime.UtcNow;
        var item = new InventoryItemEntity
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Sku = sku,
            Quantity = request.Quantity,
            Location = request.Location.Trim(),
            Status = "Active",
            Category = request.Category.Trim(),
            Description = request.Description?.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _db.InventoryItems.Add(item);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = ToDto(item);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, dto);
    }

    [HttpPost("{id:guid}/stock")]
    public async Task<ActionResult<InventoryItem>> UpdateStock(Guid id, [FromBody] UpdateStockRequest request, CancellationToken cancellationToken)
    {
        if (request.NewQuantity < 0)
        {
            return BadRequest("New quantity must be non-negative.");
        }

        var item = await _db.InventoryItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        // Explicit optimistic concurrency check using RowVersion from client.
        if (!item.RowVersion.SequenceEqual(request.RowVersion))
        {
            return Conflict("The item was updated by someone else. Refresh and try again.");
        }

        var oldQuantity = item.Quantity;
        item.Quantity = request.NewQuantity;
        item.UpdatedAtUtc = DateTime.UtcNow;

        _db.StockTransactions.Add(new StockTransaction
        {
            InventoryItemId = item.Id,
            ChangedBy = string.IsNullOrWhiteSpace(request.ChangedBy) ? "Unknown" : request.ChangedBy.Trim(),
            ChangedAtUtc = request.ChangedAtUtc.UtcDateTime,
            OldQuantity = oldQuantity,
            NewQuantity = request.NewQuantity,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim()
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The item was updated by someone else. Refresh and try again.");
        }

        return Ok(ToDto(item));
    }

    [HttpGet("{id:guid}/audit")]
    public async Task<ActionResult<PagedResult<StockAuditEntry>>> Audit(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Max(1, pageSize);

        var baseQuery = _db.StockTransactions
            .AsNoTracking()
            .Where(x => x.InventoryItemId == id);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery
            .OrderByDescending(x => x.ChangedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new StockAuditEntry(
                ChangedBy: x.ChangedBy,
                ChangedAt: new DateTimeOffset(DateTime.SpecifyKind(x.ChangedAtUtc, DateTimeKind.Utc)),
                OldQuantity: x.OldQuantity,
                NewQuantity: x.NewQuantity))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<StockAuditEntry>(items, page, pageSize, totalCount));
    }

    private static InventoryItem ToDto(InventoryItemEntity entity)
    {
        return new InventoryItem
        {
            Id = entity.Id,
            Name = entity.Name,
            Sku = entity.Sku,
            Quantity = entity.Quantity,
            Location = entity.Location,
            Status = entity.Status,
            Category = entity.Category,
            Description = entity.Description,
            RowVersion = entity.RowVersion.ToArray()
        };
    }
}
