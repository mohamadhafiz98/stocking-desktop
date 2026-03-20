namespace Stocking.Desktop.Infrastructure.Services;

public sealed class UserSession : IUserSession
{
    public bool IsAuthenticated { get; private set; }

    public string? AccessToken { get; private set; }
    public string[] Roles { get; private set; } = Array.Empty<string>();
    public string? UserName { get; private set; }

    public void Set(string accessToken, string userName, string[] roles)
    {
        AccessToken = accessToken;
        UserName = userName;
        Roles = roles;
        IsAuthenticated = true;
    }

    public void Clear()
    {
        AccessToken = null;
        UserName = null;
        Roles = Array.Empty<string>();
        IsAuthenticated = false;
    }
}

