using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Stocking.Desktop.Infrastructure.Errors;
using Stocking.Desktop.Infrastructure.Navigation;
using Stocking.Desktop.Infrastructure.Services;
using Stocking.Shared.Auth;

namespace Stocking.Desktop.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string usernameOrEmail = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private bool rememberMe;

    [ObservableProperty]
    private string statusMessage = "Enter credentials to sign in.";

    [ObservableProperty]
    private string? errorMessage;

    private readonly IAuthService _authService;
    private readonly IUserSession _session;
    private readonly INavigationService _navigationService;
    private readonly IAppSessionManager _appSessionManager;
    private readonly IRememberMeService _rememberMeService;
    private readonly IErrorMessageService _errorMessageService;
    private readonly INotificationService _notificationService;

    public LoginViewModel(
        IAuthService authService,
        IUserSession session,
        INavigationService navigationService,
        IAppSessionManager appSessionManager,
        IRememberMeService rememberMeService,
        IErrorMessageService errorMessageService,
        INotificationService notificationService)
    {
        _authService = authService;
        _session = session;
        _navigationService = navigationService;
        _appSessionManager = appSessionManager;
        _rememberMeService = rememberMeService;
        _errorMessageService = errorMessageService;
        _notificationService = notificationService;

        var pendingMessage = _appSessionManager.ConsumePendingLoginMessage();
        if (!string.IsNullOrWhiteSpace(pendingMessage))
        {
            ErrorMessage = pendingMessage;
            StatusMessage = "Please sign in to continue.";
        }
    }

    private bool CanLogin()
    {
        if (IsBusy)
            return false;

        return !string.IsNullOrWhiteSpace(UsernameOrEmail) &&
               !string.IsNullOrWhiteSpace(Password);
    }

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task Login(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        StatusMessage = "Signing in...";
        IsBusy = true;
        LoginCommand.NotifyCanExecuteChanged();

        try
        {
            var request = new LoginRequest(UsernameOrEmail, Password);
            var response = await _authService.LoginAsync(request, cancellationToken);

            _session.Set(response.AccessToken, response.UserName, response.Roles);

            if (RememberMe)
            {
                _rememberMeService.Save(response.AccessToken, response.UserName, response.Roles);
            }
            else
            {
                _rememberMeService.Clear();
            }

            StatusMessage = "Login successful.";
            _notificationService.Success($"Welcome back, {response.UserName}.");
            _navigationService.NavigateTo<DashboardViewModel>();
        }
        catch (Exception ex)
        {
            StatusMessage = "Sign in failed.";
            ErrorMessage = _errorMessageService.ForException(ex);
            _notificationService.Error(ErrorMessage);
        }
        finally
        {
            IsBusy = false;
            LoginCommand.NotifyCanExecuteChanged();
        }
    }

    partial void OnUsernameOrEmailChanged(string value) => LoginCommand.NotifyCanExecuteChanged();
    partial void OnPasswordChanged(string value) => LoginCommand.NotifyCanExecuteChanged();
    partial void OnIsBusyChanged(bool value) => LoginCommand.NotifyCanExecuteChanged();
}

