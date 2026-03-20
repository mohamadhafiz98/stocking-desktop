using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.IO;
using Microsoft.Extensions.Logging;

namespace Stocking.Desktop.Infrastructure.Services;

public sealed class RememberMeService : IRememberMeService
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Stocking.Desktop.RememberMe.v1");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IUserSession _userSession;
    private readonly ILogger<RememberMeService> _logger;
    private readonly string _dataFilePath;

    public RememberMeService(IUserSession userSession, ILogger<RememberMeService> logger)
    {
        _userSession = userSession;
        _logger = logger;

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var directory = Path.Combine(appData, "Stocking");
        _dataFilePath = Path.Combine(directory, "rememberme.dat");
    }

    public void Save(string accessToken, string userName, string[] roles)
    {
        var payload = new RememberedSession(accessToken, userName, roles);
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var clearBytes = Encoding.UTF8.GetBytes(json);
        var encrypted = ProtectedData.Protect(clearBytes, Entropy, DataProtectionScope.CurrentUser);

        Directory.CreateDirectory(Path.GetDirectoryName(_dataFilePath)!);
        File.WriteAllBytes(_dataFilePath, encrypted);
    }

    public bool TryRestoreSession()
    {
        if (!File.Exists(_dataFilePath))
        {
            return false;
        }

        try
        {
            var encrypted = File.ReadAllBytes(_dataFilePath);
            var clearBytes = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
            var json = Encoding.UTF8.GetString(clearBytes);
            var payload = JsonSerializer.Deserialize<RememberedSession>(json, JsonOptions);

            if (payload is null ||
                string.IsNullOrWhiteSpace(payload.AccessToken) ||
                string.IsNullOrWhiteSpace(payload.UserName))
            {
                Clear();
                return false;
            }

            _userSession.Set(payload.AccessToken, payload.UserName, payload.Roles ?? Array.Empty<string>());
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to restore remembered session. Clearing persisted remember-me data.");
            Clear();
            return false;
        }
    }

    public void Clear()
    {
        if (!File.Exists(_dataFilePath))
        {
            return;
        }

        try
        {
            File.Delete(_dataFilePath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to clear remember-me data at {Path}.", _dataFilePath);
        }
    }

    private sealed record RememberedSession(string AccessToken, string UserName, string[] Roles);
}
