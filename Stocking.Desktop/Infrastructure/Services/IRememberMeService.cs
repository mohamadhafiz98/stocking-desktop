namespace Stocking.Desktop.Infrastructure.Services;

public interface IRememberMeService
{
    void Save(string accessToken, string userName, string[] roles);

    bool TryRestoreSession();

    void Clear();
}
