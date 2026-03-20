using Microsoft.Extensions.Options;

namespace Stocking.Desktop.Infrastructure.Configuration;

public sealed class AppSettingsValidator : IValidateOptions<AppSettings>
{
    public ValidateOptionsResult Validate(string? name, AppSettings options)
    {
        if (string.IsNullOrWhiteSpace(options.Api.BaseUrl))
        {
            return ValidateOptionsResult.Fail("Api:BaseUrl is required.");
        }

        if (!Uri.TryCreate(options.Api.BaseUrl, UriKind.Absolute, out var uri))
        {
            return ValidateOptionsResult.Fail("Api:BaseUrl must be a valid absolute URL.");
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return ValidateOptionsResult.Fail("Api:BaseUrl must use HTTPS.");
        }

        return ValidateOptionsResult.Success;
    }
}
