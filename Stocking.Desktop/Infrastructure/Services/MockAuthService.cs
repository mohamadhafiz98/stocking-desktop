using Stocking.Shared.Auth;
using Stocking.Desktop.Infrastructure.Security;

namespace Stocking.Desktop.Infrastructure.Services;

public sealed class MockAuthService : IAuthService
{
    // Mock users for Phase 2. Passwords are stored as SHA-256 hashes to avoid plain-text secrets.
    private const string AdminUser = "admin@example.com";
    private const string AdminPasswordHash = "240BE518FABD2724DDB6F04EEB1DA5967448D7E831C08C8FA822809F74C720A9";
    private const string ManagerUser = "manager@example.com";
    private const string ManagerPasswordHash = "866485796CFA8D7C0CF7111640205B83076433547577511D81F8030AE99ECEA5";

    public Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var passwordHash = PasswordHashing.ComputeSha256(request.Password);

        if (string.Equals(request.UsernameOrEmail, AdminUser, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(passwordHash, AdminPasswordHash, StringComparison.Ordinal))
        {
            return Task.FromResult(new LoginResponse(
                AccessToken: "mock-admin-token",
                ExpiresInSeconds: 3600,
                Roles: new[] { "Admin" },
                UserName: "Admin"));
        }

        if (string.Equals(request.UsernameOrEmail, ManagerUser, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(passwordHash, ManagerPasswordHash, StringComparison.Ordinal))
        {
            return Task.FromResult(new LoginResponse(
                AccessToken: "mock-manager-token",
                ExpiresInSeconds: 3600,
                Roles: new[] { "Manager" },
                UserName: "Manager"));
        }

        throw new UnauthorizedAccessException("Invalid username/password.");
    }
}

