namespace Stocking.Desktop.Infrastructure.Services;

public interface INotificationService
{
    event Action<AppNotification>? NotificationRaised;

    void Info(string message);

    void Success(string message);

    void Error(string message);
}
