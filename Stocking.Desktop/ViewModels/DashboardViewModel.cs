using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Stocking.Desktop.Infrastructure.Configuration;
using Stocking.Desktop.Infrastructure.Errors;
using Stocking.Desktop.Infrastructure.Navigation;
using Stocking.Desktop.Infrastructure.Services;
using Stocking.Shared.Inventory;
using Microsoft.Extensions.Options;

namespace Stocking.Desktop.ViewModels;

public partial class DashboardViewModel : ViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IUserSession _session;
    private readonly IRememberMeService _rememberMeService;
    private readonly INavigationService _navigationService;
    private readonly IErrorMessageService _errorMessageService;
    private readonly IInventoryEditContext _inventoryEditContext;
    private readonly int _defaultPageSize;

    public string UserName { get; }
    public string RolesText { get; }
    public bool IsAdmin { get; }
    public bool CanAddItem => IsAdmin;
    public bool CanViewAudit => IsAdmin;
    public int LowStockThreshold { get; }

    public ObservableCollection<InventoryItem> Items { get; } = new();
    public ObservableCollection<StockAuditEntry> AuditEntries { get; } = new();

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private bool lowStockOnly;

    [ObservableProperty]
    private InventoryItem? selectedItem;

    [ObservableProperty]
    private string statusMessage = "Loading inventory...";

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private int currentPage = 1;

    [ObservableProperty]
    private int totalCount;

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)_defaultPageSize));

    public string SelectionTitle =>
        SelectedItem is null ? "No item selected" : $"{SelectedItem.Name} ({SelectedItem.Sku})";

    public string SelectionSubtitle =>
        SelectedItem is null
            ? "Select an inventory row to view details."
            : $"Qty: {SelectedItem.Quantity} | Location: {SelectedItem.Location} | Status: {SelectedItem.Status}";

    public DashboardViewModel(
        IInventoryService inventoryService,
        IUserSession session,
        IRememberMeService rememberMeService,
        INavigationService navigationService,
        IErrorMessageService errorMessageService,
        IInventoryEditContext inventoryEditContext,
        IOptions<AppSettings> settings)
    {
        _inventoryService = inventoryService;
        _session = session;
        _rememberMeService = rememberMeService;
        _navigationService = navigationService;
        _errorMessageService = errorMessageService;
        _inventoryEditContext = inventoryEditContext;

        _defaultPageSize = Math.Max(1, settings.Value.Inventory.DefaultPageSize);
        LowStockThreshold = settings.Value.Inventory.LowStockThreshold;

        UserName = session.UserName ?? "Unknown";
        RolesText = session.Roles.Length == 0 ? "No roles" : string.Join(", ", session.Roles);
        IsAdmin = session.Roles.Any(r => string.Equals(r, "Admin", StringComparison.OrdinalIgnoreCase));

        _ = LoadInventory(CancellationToken.None);
    }

    partial void OnSelectedItemChanged(InventoryItem? value)
    {
        OnPropertyChanged(nameof(SelectionTitle));
        OnPropertyChanged(nameof(SelectionSubtitle));
        OpenUpdateStockCommand.NotifyCanExecuteChanged();
        _ = LoadAuditForSelection(CancellationToken.None);
    }

    partial void OnIsBusyChanged(bool value)
    {
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private async Task LoadInventory(CancellationToken cancellationToken)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        StatusMessage = "Loading inventory...";

        try
        {
            var query = new InventoryQuery(
                Search: SearchText?.Trim(),
                Page: CurrentPage,
                PageSize: _defaultPageSize,
                LowStockOnly: LowStockOnly);

            var result = await _inventoryService.GetInventoryAsync(query, cancellationToken);

            Items.Clear();
            foreach (var item in result.Items)
            {
                Items.Add(item);
            }

            TotalCount = result.TotalCount;
            CurrentPage = result.Page;
            OnPropertyChanged(nameof(TotalPages));
            PreviousPageCommand.NotifyCanExecuteChanged();
            NextPageCommand.NotifyCanExecuteChanged();

            StatusMessage = $"Loaded {Items.Count} item(s).";
        }
        catch (Exception ex)
        {
            ErrorMessage = _errorMessageService.ForException(ex);
            StatusMessage = "Inventory unavailable.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task Search(CancellationToken cancellationToken)
    {
        CurrentPage = 1;
        await LoadInventory(cancellationToken);
    }

    [RelayCommand]
    private async Task ApplyFilters(CancellationToken cancellationToken)
    {
        CurrentPage = 1;
        await LoadInventory(cancellationToken);
    }

    private bool CanGoPreviousPage() => !IsBusy && CurrentPage > 1;

    [RelayCommand(CanExecute = nameof(CanGoPreviousPage))]
    private async Task PreviousPage(CancellationToken cancellationToken)
    {
        if (CurrentPage <= 1)
        {
            return;
        }

        CurrentPage--;
        await LoadInventory(cancellationToken);
    }

    private bool CanGoNextPage() => !IsBusy && CurrentPage < TotalPages;

    [RelayCommand(CanExecute = nameof(CanGoNextPage))]
    private async Task NextPage(CancellationToken cancellationToken)
    {
        if (CurrentPage >= TotalPages)
        {
            return;
        }

        CurrentPage++;
        await LoadInventory(cancellationToken);
    }

    private bool CanOpenUpdateStock() => SelectedItem is not null;

    [RelayCommand(CanExecute = nameof(CanOpenUpdateStock))]
    private void OpenUpdateStock()
    {
        if (SelectedItem is null)
        {
            return;
        }

        _inventoryEditContext.SetForUpdate(SelectedItem);
        _navigationService.NavigateTo<UpdateStockViewModel>();
    }

    [RelayCommand]
    private void OpenUpdateStockForItem(InventoryItem? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedItem = item;
        OpenUpdateStock();
    }

    [RelayCommand]
    private void OpenAddItem()
    {
        if (!IsAdmin)
        {
            StatusMessage = "Only Admin can add items.";
            return;
        }

        _navigationService.NavigateTo<AddItemViewModel>();
    }

    [RelayCommand]
    private void Logout()
    {
        _session.Clear();
        _rememberMeService.Clear();
        _navigationService.NavigateTo<LoginViewModel>();
    }

    private async Task LoadAuditForSelection(CancellationToken cancellationToken)
    {
        AuditEntries.Clear();

        if (!CanViewAudit || SelectedItem is null)
        {
            return;
        }

        try
        {
            var result = await _inventoryService.GetAuditAsync(SelectedItem.Id, new AuditQuery(1, 10), cancellationToken);
            foreach (var entry in result.Items)
            {
                AuditEntries.Add(entry);
            }
        }
        catch
        {
            // Keep audit panel non-blocking for dashboard usage.
        }
    }
}

