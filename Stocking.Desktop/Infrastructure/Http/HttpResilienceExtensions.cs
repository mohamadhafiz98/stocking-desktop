using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Stocking.Desktop.Infrastructure.Http;

public static class HttpResilienceExtensions
{
    public static IHttpClientBuilder AddApiRetryPolicy(this IHttpClientBuilder builder)
    {
        builder.AddResilienceHandler("api-retry", resilience =>
        {
            resilience.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromMilliseconds(200),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true
            });
        });

        return builder;
    }
}
