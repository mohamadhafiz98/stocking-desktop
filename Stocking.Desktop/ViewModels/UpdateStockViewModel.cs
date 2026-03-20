using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Stocking.Desktop.Infrastructure.Errors;
using Stocking.Desktop.Infrastructure.Navigation;
using Stocking.Desktop.Infrastructure.Services;
using Stocking.Shared.Inventory;

namespace Stocking.Desktop.ViewModels;

public partial class UpdateStockViewModel : ViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IInventoryEditContext _inventoryEditContext;
    private readonly IUserSession _session;
    private readonly INavigationService _navigationService;
    private readonly IErrorMessageService _errorMessageService;
    private readonly IDialogService _dialogService;
    private readonly INotificationService _notificationService;

    private Guid _itemId;
    private byte[] _rowVersion = Array.Empty<byte>();
    private int _oldQuantity;

    [ObservableProperty]
    private string itemName = string.Empty;

    [ObservableProperty]
    private string sku = string.Empty;

    [ObservableProperty]
    private string location = string.Empty;

    [ObservableProperty]
    private int currentQuantity;

    [ObservableProperty]
    private int newQuantity;

    [ObservableProperty]
    private string? reason;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string? errorMessage;

    public UpdateStockViewModel(
        IInventoryService inventoryService,
        IInventoryEditContext inventoryEditContext,
        IUserSession session,
        INavigationService navigationService,
        IErrorMessageService errorMessageService,
        IDialogService dialogService,
        INotificationService notificationService)
    {
        _inventoryService = inventoryService;
        _inventoryEditContext = inventoryEditContext;
        _session = session;
        _navigationService = navigationService;
        _errorMessageService = errorMessageService;
        _dialogService = dialogService;
        _notificationService = notificationService;

        var item = _inventoryEditContext.ConsumeForUpdate();
        if (item is null)
        {
            _dialogService.Info("No item selected for update.", "Update Stock");
            _navigationService.NavigateTo<DashboardViewModel>();
            return;
        }

        _itemId = item.Id;
        _rowVersion = item.RowVersion.ToArray();
        _oldQuantity = item.Quantity;

        ItemName = item.Name;
        Sku = item.Sku;
        Location = item.Location;
        CurrentQuantity = item.Quantity;
        NewQuantity = item.Quantity;
    }

    private bool CanSave()
    {
        return !IsBusy && NewQuantity >= 0;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        IsBusy = true;

        try
        {
            if (!_dialogService.Confirm(
                    $"Confirm stock update for {ItemName} ({Sku})\nOld Quantity: {_oldQuantity}\nNew Quantity: {NewQuantity}",
                    "Confirm Stock Update"))
            {
                return;
            }

            var request = new UpdateStockRequest(
                NewQuantity: NewQuantity,
                RowVersion: _rowVersion.ToArray(),
                Reason: string.IsNullOrWhiteSpace(Reason) ? null : Reason.Trim(),
                ChangedBy: _session.UserName ?? "Unknown",
                ChangedAtUtc: DateTimeOffset.UtcNow,
                OldQuantity: _oldQuantity);

            var updated = await _inventoryService.UpdateStockAsync(_itemId, request, cancellationToken);
            _notificationService.Success("Stock updated successfully.");

            _inventoryEditContext.SetForUpdate(updated);
            _navigationService.NavigateTo<DashboardViewModel>();
        }
        catch (InventoryConflictException ex)
        {
            ErrorMessage = ex.Message;
            var shouldRefresh = _dialogService.Confirm(
                "This item was changed by someone else. Refresh latest item and re-apply your change?",
                "Concurrency Conflict");

            if (shouldRefresh)
            {
                await RefreshLatest(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = _errorMessageService.ForException(ex);
            _notificationService.Error(ErrorMessage);
        }
        finally
        {
            IsBusy = false;
            SaveCommand.NotifyCanExecuteChanged();
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        _navigationService.NavigateTo<DashboardViewModel>();
    }

    [RelayCommand]
    private async Task RefreshLatest(CancellationToken cancellationToken)
    {
        var latest = await _inventoryService.GetItemByIdAsync(_itemId, cancellationToken);
        if (latest is null)
        {
            ErrorMessage = "Item no longer exists.";
            return;
        }

        _rowVersion = latest.RowVersion.ToArray();
        _oldQuantity = latest.Quantity;
        CurrentQuantity = latest.Quantity;
        NewQuantity = latest.Quantity;
        Location = latest.Location;
    }

    partial void OnNewQuantityChanged(int value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnIsBusyChanged(bool value) => SaveCommand.NotifyCanExecuteChanged();
}
