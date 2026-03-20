namespace Stocking.Desktop.Infrastructure.Configuration;

public sealed class AppSettings
{
    public string Environment { get; init; } = "Dev";

    public ApiSettings Api { get; init; } = new();

    public InventorySettings Inventory { get; init; } = new();

    public SessionSettings Session { get; init; } = new();

    public ConnectionSettings Connection { get; init; } = new();
}

public sealed class ApiSettings
{
    public string BaseUrl { get; init; } = "https://localhost:5001";
}

public sealed class InventorySettings
{
    public int DefaultPageSize { get; init; } = 50;
    public int LowStockThreshold { get; init; } = 10;
    public bool UseMockData { get; init; } = true;
    public int MockItemCount { get; init; } = 2500;
}

public sealed class SessionSettings
{
    public int InactivityTimeoutMinutes { get; init; } = 60;
}

public sealed class ConnectionSettings
{
    public string HealthPath { get; init; } = "/health";

    public int PollIntervalSeconds { get; init; } = 15;

    public int TimeoutSeconds { get; init; } = 5;
}

