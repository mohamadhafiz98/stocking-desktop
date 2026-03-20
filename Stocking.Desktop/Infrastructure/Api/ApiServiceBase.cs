using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Stocking.Desktop.Infrastructure.Errors;
using Stocking.Desktop.Infrastructure.Services;

namespace Stocking.Desktop.Infrastructure.Api;

public abstract class ApiServiceBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IAppSessionManager _sessionManager;
    private readonly IErrorMessageService _errorMessageService;

    protected ApiServiceBase(
        IHttpClientFactory httpClientFactory,
        IAppSessionManager sessionManager,
        IErrorMessageService errorMessageService)
    {
        _httpClientFactory = httpClientFactory;
        _sessionManager = sessionManager;
        _errorMessageService = errorMessageService;
    }

    protected async Task<TResponse?> GetAsync<TResponse>(string relativeUrl, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("ApiAuthenticated");
        using var response = await client.GetAsync(relativeUrl, cancellationToken);
        await EnsureSuccessOrThrowAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
    }

    protected async Task<TResponse?> PostAsync<TRequest, TResponse>(
        string relativeUrl,
        TRequest payload,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("ApiAuthenticated");
        using var response = await client.PostAsJsonAsync(relativeUrl, payload, JsonOptions, cancellationToken);
        await EnsureSuccessOrThrowAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
    }

    protected async Task PostAsync<TRequest>(string relativeUrl, TRequest payload, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("ApiAuthenticated");
        using var response = await client.PostAsJsonAsync(relativeUrl, payload, JsonOptions, cancellationToken);
        await EnsureSuccessOrThrowAsync(response, cancellationToken);
    }

    private async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            _sessionManager.HandleUnauthorized();
            throw new ApiUnauthorizedException();
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var userMessage = _errorMessageService.ForStatusCode(response.StatusCode);
        throw new ApiException(response.StatusCode, body, userMessage);
    }
}
