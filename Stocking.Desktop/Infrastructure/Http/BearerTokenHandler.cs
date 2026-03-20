using System.Net.Http;
using System.Net.Http.Headers;
using Stocking.Desktop.Infrastructure.Services;

namespace Stocking.Desktop.Infrastructure.Http;

public sealed class BearerTokenHandler : DelegatingHandler
{
    private readonly IUserSession _session;

    public BearerTokenHandler(IUserSession session)
    {
        _session = session;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_session.AccessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
