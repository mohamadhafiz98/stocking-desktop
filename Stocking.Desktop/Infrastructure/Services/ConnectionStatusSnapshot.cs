namespace Stocking.Desktop.Infrastructure.Services;

public sealed record ConnectionStatusSnapshot(
    ConnectionState State,
    string Message,
    string ColorHex,
    DateTimeOffset CheckedAtUtc);
