using System.Windows;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Stocking.Desktop.Infrastructure.Navigation;
using Stocking.Desktop.Infrastructure.Services;
using Stocking.Desktop.ViewModels;
using Serilog;
using System.Windows.Threading;

namespace Stocking.Desktop;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private IHost? _host;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = Infrastructure.Bootstrap.AppHost.CreateHostBuilder()
            .Build();

        await _host.StartAsync();

        var navigation = _host.Services.GetRequiredService<INavigationService>();
        var rememberMe = _host.Services.GetRequiredService<IRememberMeService>();
        var restored = rememberMe.TryRestoreSession();

        // Startup route: remembered session => dashboard, otherwise login.
        if (restored)
        {
            navigation.NavigateTo<DashboardViewModel>();
        }
        else
        {
            navigation.NavigateTo<LoginViewModel>();
        }

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unhandled UI exception.");
        MessageBox.Show("Unexpected error occurred. Please restart the app.", "Stocking", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void OnCurrentDomainUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            Log.Fatal(ex, "Unhandled non-UI exception.");
        }
        else
        {
            Log.Fatal("Unhandled non-UI exception object: {ExceptionObject}", e.ExceptionObject);
        }
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unobserved task exception.");
        e.SetObserved();
    }
}

