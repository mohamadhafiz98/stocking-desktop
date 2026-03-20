namespace Stocking.Desktop.Infrastructure.Services;

public interface IConnectionStatusService
{
    ConnectionStatusSnapshot Current { get; }

    event Action<ConnectionStatusSnapshot>? StatusChanged;
}
