namespace Stocking.Desktop.Infrastructure.Services;

public sealed class NotificationService : INotificationService
{
    public event Action<AppNotification>? NotificationRaised;

    public void Info(string message) => NotificationRaised?.Invoke(new AppNotification(message, NotificationLevel.Info));

    public void Success(string message) => NotificationRaised?.Invoke(new AppNotification(message, NotificationLevel.Success));

    public void Error(string message) => NotificationRaised?.Invoke(new AppNotification(message, NotificationLevel.Error));
}
