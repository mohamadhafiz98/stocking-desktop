using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Stocking.Desktop.Infrastructure.Configuration;

namespace Stocking.Desktop.Infrastructure.Services;

public sealed class ConnectionStatusService : BackgroundService, IConnectionStatusService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ConnectionSettings _settings;
    private readonly object _sync = new();

    private ConnectionStatusSnapshot _current = new(
        ConnectionState.Offline,
        "Checking server...",
        "#6B7280",
        DateTimeOffset.UtcNow);

    public event Action<ConnectionStatusSnapshot>? StatusChanged;

    public ConnectionStatusSnapshot Current
    {
        get
        {
            lock (_sync)
            {
                return _current;
            }
        }
    }

    public ConnectionStatusService(IHttpClientFactory httpClientFactory, IOptions<AppSettings> appSettings)
    {
        _httpClientFactory = httpClientFactory;
        _settings = appSettings.Value.Connection;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await CheckNowAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(3, _settings.PollIntervalSeconds)));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await CheckNowAsync(stoppingToken);
        }
    }

    private async Task CheckNowAsync(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("ApiHealth");
        var requestedAt = DateTimeOffset.UtcNow;

        try
        {
            using var response = await client.GetAsync(_settings.HealthPath, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                PublishIfChanged(new ConnectionStatusSnapshot(
                    ConnectionState.Online,
                    "Online",
                    "#059669",
                    requestedAt));
                return;
            }

            var state = (int)response.StatusCode >= 500
                ? ConnectionState.Offline
                : ConnectionState.Degraded;

            PublishIfChanged(new ConnectionStatusSnapshot(
                state,
                $"API unavailable ({(int)response.StatusCode})",
                state == ConnectionState.Offline ? "#DC2626" : "#D97706",
                requestedAt));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // App shutdown.
        }
        catch
        {
            PublishIfChanged(new ConnectionStatusSnapshot(
                ConnectionState.Offline,
                "Offline",
                "#DC2626",
                requestedAt));
        }
    }

    private void PublishIfChanged(ConnectionStatusSnapshot snapshot)
    {
        var shouldPublish = false;
        lock (_sync)
        {
            if (_current.State != snapshot.State || _current.Message != snapshot.Message)
            {
                _current = snapshot;
                shouldPublish = true;
            }
            else
            {
                _current = snapshot with { };
            }
        }

        if (shouldPublish)
        {
            StatusChanged?.Invoke(snapshot);
        }
    }
}

