using Stocking.Desktop.ViewModels;

namespace Stocking.Desktop.Infrastructure.Navigation;

public interface INavigationService
{
    void NavigateTo<TViewModel>() where TViewModel : class;
}

