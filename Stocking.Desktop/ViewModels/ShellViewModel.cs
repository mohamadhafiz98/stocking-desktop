using Microsoft.Extensions.Options;
using Stocking.Desktop.Infrastructure.Configuration;
using Stocking.Desktop.Infrastructure.Services;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Stocking.Desktop.ViewModels;

public sealed class ShellViewModel : ViewModelBase
{
    private object? _currentViewModel;

    public object? CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    public string EnvironmentName { get; }

    private string _connectionStatusText = "Checking server...";
    public string ConnectionStatusText
    {
        get => _connectionStatusText;
        private set => SetProperty(ref _connectionStatusText, value);
    }

    private Brush _connectionStatusBrush = CreateBrush("#6B7280");
    public Brush ConnectionStatusBrush
    {
        get => _connectionStatusBrush;
        private set => SetProperty(ref _connectionStatusBrush, value);
    }

    private string _notificationText = string.Empty;
    public string NotificationText
    {
        get => _notificationText;
        private set => SetProperty(ref _notificationText, value);
    }

    private Brush _notificationBrush = CreateBrush("#0F766E");
    public Brush NotificationBrush
    {
        get => _notificationBrush;
        private set => SetProperty(ref _notificationBrush, value);
    }

    private bool _isNotificationVisible;
    public bool IsNotificationVisible
    {
        get => _isNotificationVisible;
        private set => SetProperty(ref _isNotificationVisible, value);
    }

    private readonly DispatcherTimer _notificationTimer = new() { Interval = TimeSpan.FromSeconds(4) };

    public ShellViewModel(
        IOptions<AppSettings> settings,
        IConnectionStatusService connectionStatusService,
        INotificationService notificationService)
    {
        EnvironmentName = settings.Value.Environment;

        ApplyStatus(connectionStatusService.Current);
        connectionStatusService.StatusChanged += OnConnectionStatusChanged;

        _notificationTimer.Tick += (_, _) =>
        {
            _notificationTimer.Stop();
            IsNotificationVisible = false;
        };
        notificationService.NotificationRaised += OnNotificationRaised;
    }

    public void SetCurrentViewModel(object viewModel)
    {
        CurrentViewModel = viewModel;
    }

    private void OnConnectionStatusChanged(ConnectionStatusSnapshot snapshot)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            ApplyStatus(snapshot);
            return;
        }

        _ = dispatcher.InvokeAsync(() => ApplyStatus(snapshot));
    }

    private void ApplyStatus(ConnectionStatusSnapshot snapshot)
    {
        ConnectionStatusText = $"Connection: {snapshot.Message}";
        ConnectionStatusBrush = CreateBrush(snapshot.ColorHex);
    }

    private static Brush CreateBrush(string colorHex)
    {
        var color = (Color)ColorConverter.ConvertFromString(colorHex);
        return new SolidColorBrush(color);
    }

    private void OnNotificationRaised(AppNotification notification)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            ApplyNotification(notification);
            return;
        }

        _ = dispatcher.InvokeAsync(() => ApplyNotification(notification));
    }

    private void ApplyNotification(AppNotification notification)
    {
        NotificationText = notification.Message;
        NotificationBrush = notification.Level switch
        {
            NotificationLevel.Success => CreateBrush("#166534"),
            NotificationLevel.Error => CreateBrush("#991B1B"),
            _ => CreateBrush("#0F766E")
        };

        IsNotificationVisible = true;
        _notificationTimer.Stop();
        _notificationTimer.Start();
    }
}

