using Stocking.Desktop.Infrastructure.Api;
using Stocking.Desktop.Infrastructure.Errors;
using Stocking.Shared.Inventory;
using System.Net.Http;
using System.Net;

namespace Stocking.Desktop.Infrastructure.Services;

public sealed class InventoryService : ApiServiceBase, IInventoryService
{
    public InventoryService(
        IHttpClientFactory httpClientFactory,
        IAppSessionManager sessionManager,
        IErrorMessageService errorMessageService)
        : base(httpClientFactory, sessionManager, errorMessageService)
    {
    }

    public async Task<PagedResult<InventoryItem>> GetInventoryAsync(InventoryQuery query, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Max(1, query.PageSize);

        var url = $"/inventory?search={Uri.EscapeDataString(query.Search ?? string.Empty)}" +
                  $"&page={page}&pageSize={pageSize}&lowStockOnly={query.LowStockOnly.ToString().ToLowerInvariant()}";

        var result = await GetAsync<PagedResult<InventoryItem>>(url, cancellationToken);
        return result ?? new PagedResult<InventoryItem>(Array.Empty<InventoryItem>(), page, pageSize, 0);
    }

    public Task<InventoryItem?> GetItemByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return GetAsync<InventoryItem>($"/inventory/{id}", cancellationToken);
    }

    public async Task<PagedResult<StockAuditEntry>> GetAuditAsync(Guid itemId, AuditQuery query, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Max(1, query.PageSize);
        var url = $"/inventory/{itemId}/audit?page={page}&pageSize={pageSize}";

        var result = await GetAsync<PagedResult<StockAuditEntry>>(url, cancellationToken);
        return result ?? new PagedResult<StockAuditEntry>(Array.Empty<StockAuditEntry>(), page, pageSize, 0);
    }

    public async Task<InventoryItem> CreateItemAsync(AddInventoryItemRequest request, CancellationToken cancellationToken)
    {
        var created = await PostAsync<AddInventoryItemRequest, InventoryItem>("/inventory", request, cancellationToken);
        if (created is null)
        {
            throw new InvalidOperationException("Create item returned empty response.");
        }

        return created;
    }

    public async Task<InventoryItem> UpdateStockAsync(Guid itemId, UpdateStockRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await PostAsync<UpdateStockRequest, InventoryItem>($"/inventory/{itemId}/stock", request, cancellationToken);
            if (updated is null)
            {
                throw new InvalidOperationException("Update stock returned empty response.");
            }

            return updated;
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            throw new InventoryConflictException("This item was updated by someone else. Refresh and re-apply your change.");
        }
    }
}
