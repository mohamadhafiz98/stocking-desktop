namespace Stocking.Desktop.Infrastructure.Services;

public sealed class InventoryConflictException : Exception
{
    public InventoryConflictException(string message)
        : base(message)
    {
    }
}
