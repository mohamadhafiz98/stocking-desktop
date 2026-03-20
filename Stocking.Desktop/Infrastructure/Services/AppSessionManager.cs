using Microsoft.Extensions.Logging;
using Stocking.Desktop.Infrastructure.Errors;
using Stocking.Desktop.Infrastructure.Navigation;
using Stocking.Desktop.ViewModels;
using System.Windows;

namespace Stocking.Desktop.Infrastructure.Services;

public sealed class AppSessionManager : IAppSessionManager
{
    private readonly object _sync = new();
    private readonly IUserSession _userSession;
    private readonly INavigationService _navigationService;
    private readonly IRememberMeService _rememberMeService;
    private readonly ILogger<AppSessionManager> _logger;
    private readonly IErrorMessageService _errorMessageService;

    private string? _pendingLoginMessage;

    public AppSessionManager(
        IUserSession userSession,
        INavigationService navigationService,
        IRememberMeService rememberMeService,
        IErrorMessageService errorMessageService,
        ILogger<AppSessionManager> logger)
    {
        _userSession = userSession;
        _navigationService = navigationService;
        _rememberMeService = rememberMeService;
        _errorMessageService = errorMessageService;
        _logger = logger;
    }

    public void HandleUnauthorized()
    {
        lock (_sync)
        {
            _pendingLoginMessage = _errorMessageService.SessionExpiredMessage;
        }

        _logger.LogWarning("Unauthorized/forbidden API response detected. Clearing session and redirecting to login.");
        _userSession.Clear();
        _rememberMeService.Clear();

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            _navigationService.NavigateTo<LoginViewModel>();
            return;
        }

        _ = dispatcher.InvokeAsync(() => _navigationService.NavigateTo<LoginViewModel>());
    }

    public string? ConsumePendingLoginMessage()
    {
        lock (_sync)
        {
            var message = _pendingLoginMessage;
            _pendingLoginMessage = null;
            return message;
        }
    }
}
