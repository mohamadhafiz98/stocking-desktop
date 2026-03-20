namespace Stocking.Desktop.Infrastructure.Services;

public interface IAppSessionManager
{
    void HandleUnauthorized();

    string? ConsumePendingLoginMessage();
}
