using Microsoft.Extensions.DependencyInjection;
using Stocking.Desktop.ViewModels;

namespace Stocking.Desktop.Infrastructure.Navigation;

public sealed class NavigationService : INavigationService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ShellViewModel _shell;

    public NavigationService(IServiceProvider serviceProvider, ShellViewModel shell)
    {
        _serviceProvider = serviceProvider;
        _shell = shell;
    }

    public void NavigateTo<TViewModel>() where TViewModel : class
    {
        var vm = _serviceProvider.GetRequiredService<TViewModel>();
        _shell.SetCurrentViewModel(vm);
    }
}

