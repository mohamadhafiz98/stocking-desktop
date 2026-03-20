namespace Stocking.Desktop.Infrastructure.Services;

public interface IUserSession
{
    bool IsAuthenticated { get; }
    string? AccessToken { get; }
    string[] Roles { get; }
    string? UserName { get; }

    void Set(string accessToken, string userName, string[] roles);
    void Clear();
}

