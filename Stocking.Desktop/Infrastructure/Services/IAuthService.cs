using Stocking.Shared.Auth;

namespace Stocking.Desktop.Infrastructure.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}

