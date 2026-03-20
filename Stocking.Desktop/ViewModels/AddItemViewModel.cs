using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Stocking.Desktop.Infrastructure.Errors;
using Stocking.Desktop.Infrastructure.Navigation;
using Stocking.Desktop.Infrastructure.Services;
using Stocking.Shared.Inventory;

namespace Stocking.Desktop.ViewModels;

public partial class AddItemViewModel : ViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly INavigationService _navigationService;
    private readonly IErrorMessageService _errorMessageService;
    private readonly INotificationService _notificationService;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string sku = string.Empty;

    [ObservableProperty]
    private int quantity;

    [ObservableProperty]
    private string location = string.Empty;

    [ObservableProperty]
    private string category = string.Empty;

    [ObservableProperty]
    private string? description;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string? errorMessage;

    public AddItemViewModel(
        IInventoryService inventoryService,
        INavigationService navigationService,
        IErrorMessageService errorMessageService,
        INotificationService notificationService)
    {
        _inventoryService = inventoryService;
        _navigationService = navigationService;
        _errorMessageService = errorMessageService;
        _notificationService = notificationService;
    }

    private bool CanSave()
    {
        return !IsBusy &&
               !string.IsNullOrWhiteSpace(Name) &&
               !string.IsNullOrWhiteSpace(Sku) &&
               !string.IsNullOrWhiteSpace(Location) &&
               !string.IsNullOrWhiteSpace(Category) &&
               Quantity >= 0;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        IsBusy = true;

        try
        {
            var request = new AddInventoryItemRequest(
                Name.Trim(),
                Sku.Trim(),
                Quantity,
                Location.Trim(),
                Category.Trim(),
                string.IsNullOrWhiteSpace(Description) ? null : Description.Trim());

            await _inventoryService.CreateItemAsync(request, cancellationToken);
            _notificationService.Success("Item created successfully.");
            _navigationService.NavigateTo<DashboardViewModel>();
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

    partial void OnNameChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnSkuChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnLocationChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnCategoryChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnQuantityChanged(int value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnIsBusyChanged(bool value) => SaveCommand.NotifyCanExecuteChanged();
}
