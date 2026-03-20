namespace Stocking.Shared.Auth;

public sealed record LoginRequest(string UsernameOrEmail, string Password);

