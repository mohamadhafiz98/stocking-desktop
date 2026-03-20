namespace Stocking.Shared.Auth;

public sealed record LoginResponse(
    string AccessToken,
    int ExpiresInSeconds,
    string[] Roles,
    string UserName);

