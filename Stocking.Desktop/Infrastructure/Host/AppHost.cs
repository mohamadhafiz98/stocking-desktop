using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Stocking.Desktop.Infrastructure.Configuration;
using Stocking.Desktop.Infrastructure.Errors;
using Stocking.Desktop.Infrastructure.Http;
using Stocking.Desktop.Infrastructure.Services;
using Stocking.Desktop.Infrastructure.Navigation;
using Stocking.Desktop.ViewModels;
using Serilog;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Stocking.Desktop.Infrastructure.Bootstrap;

public static class AppHost
{
    public static IHostBuilder CreateHostBuilder(string[]? args = null)
    {
        var logsDir = Path.Combine(AppContext.BaseDirectory, "logs");
        Directory.CreateDirectory(logsDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(
                Path.Combine(logsDir, "stocking.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14)
            .CreateLogger();

        return Host.CreateDefaultBuilder(args)
            .UseContentRoot(AppContext.BaseDirectory)
            .ConfigureAppConfiguration((_, configBuilder) =>
            {
                var appDataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Stocking");
                Directory.CreateDirectory(appDataDir);

                var userConfigPath = Path.Combine(appDataDir, "user-settings.json");
                if (!File.Exists(userConfigPath))
                {
                    var seeded = new
                    {
                        Environment = "Dev",
                        Api = new
                        {
                            BaseUrl = "https://localhost:5001"
                        }
                    };

                    var json = JsonSerializer.Serialize(seeded, new JsonSerializerOptions
                    {
                        WriteIndented = true
                    });
                    File.WriteAllText(userConfigPath, json);
                }

                // First-run/local override config for API URL + environment.
                configBuilder.AddJsonFile(userConfigPath, optional: true, reloadOnChange: true);
            })
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                services.AddSingleton<IValidateOptions<AppSettings>, AppSettingsValidator>();
                services.AddOptions<AppSettings>()
                    .Bind(context.Configuration)
                    .ValidateOnStart();

                // Shell drives top-level navigation via ViewModel swapping.
                services.AddSingleton<ShellViewModel>();

                // Navigation for swapping Shell.CurrentViewModel.
                services.AddSingleton<INavigationService, NavigationService>();

                // Session + auth (mock in Phase 2).
                services.AddSingleton<IUserSession, UserSession>();
                services.AddSingleton<IAuthService, ApiAuthService>();
                services.AddSingleton<IAppSessionManager, AppSessionManager>();
                services.AddSingleton<IRememberMeService, RememberMeService>();
                services.AddSingleton<IInventoryEditContext, InventoryEditContext>();
                services.AddSingleton<IDialogService, DialogService>();
                services.AddSingleton<INotificationService, NotificationService>();
                services.AddSingleton<InventoryService>();
                services.AddSingleton<MockInventoryService>();
                services.AddSingleton<IInventoryService>(sp =>
                {
                    var settings = sp.GetRequiredService<IOptions<AppSettings>>().Value;
                    return settings.Inventory.UseMockData
                        ? sp.GetRequiredService<MockInventoryService>()
                        : sp.GetRequiredService<InventoryService>();
                });
                services.AddSingleton<IErrorMessageService, ErrorMessageService>();

                // Http client plumbing (base URL + auth header injection).
                services.AddTransient<BearerTokenHandler>();
                services.AddHttpClient("ApiAuthenticated", (sp, client) =>
                {
                    var settings = sp.GetRequiredService<IOptions<AppSettings>>().Value;
                    client.BaseAddress = new Uri(settings.Api.BaseUrl);
                    client.Timeout = TimeSpan.FromSeconds(Math.Max(3, settings.Connection.TimeoutSeconds));
                })
                .AddHttpMessageHandler<BearerTokenHandler>()
                .AddApiRetryPolicy();

                services.AddHttpClient("ApiHealth", (sp, client) =>
                {
                    var settings = sp.GetRequiredService<IOptions<AppSettings>>().Value;
                    client.BaseAddress = new Uri(settings.Api.BaseUrl);
                    client.Timeout = TimeSpan.FromSeconds(Math.Max(3, settings.Connection.TimeoutSeconds));
                });

                // Background connection status monitoring for status bar binding.
                services.AddSingleton<ConnectionStatusService>();
                services.AddSingleton<IConnectionStatusService>(sp => sp.GetRequiredService<ConnectionStatusService>());
                services.AddHostedService(sp => sp.GetRequiredService<ConnectionStatusService>());

                // ViewModels (transient so each navigation instance can get fresh state later).
                services.AddTransient<LoginViewModel>();
                services.AddTransient<DashboardViewModel>();
                services.AddTransient<AddItemViewModel>();
                services.AddTransient<UpdateStockViewModel>();

                // Window is resolved from DI so it can receive its ShellViewModel.
                services.AddTransient<MainWindow>();
            });
    }
}

