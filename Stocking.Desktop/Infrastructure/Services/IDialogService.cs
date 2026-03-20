namespace Stocking.Desktop.Infrastructure.Services;

public interface IDialogService
{
    bool Confirm(string message, string title);

    void Info(string message, string title);
}
