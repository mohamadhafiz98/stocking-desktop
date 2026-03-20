using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Stocking.Shared.Auth;

namespace Stocking.Desktop.Infrastructure.Services;

public sealed class ApiAuthService : IAuthService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;

    public ApiAuthService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("ApiAuthenticated");
        using var response = await client.PostAsJsonAsync("/auth/login", request, JsonOptions, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("Invalid username/password.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Auth request failed with status {(int)response.StatusCode}.");
        }

        var payload = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions, cancellationToken);
        if (payload is null)
        {
            throw new InvalidOperationException("Login response was empty.");
        }

        return payload;
    }
}
