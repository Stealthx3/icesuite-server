using System.Net;
using IceSample.Plugin.Companion;

namespace IceSample.Plugin.Configuration;

/// <summary>Checks settings before they are saved. The dashboard page runs the same rules, so the person sees them
/// before saving; this is the server's own guard.</summary>
public static class ConfigurationValidator
{
    /// <summary>The longest cache life the settings page offers, in days.</summary>
    public const int MaxCacheDays = 365;

    /// <summary>Returns every problem with <paramref name="config"/>; an empty list means it can be saved.</summary>
    /// <param name="config">The settings to check.</param>
    /// <returns>Plain-language problems, one per setting.</returns>
    public static IReadOnlyList<string> Validate(PluginConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var errors = new List<string>();

        if (!string.IsNullOrWhiteSpace(config.CompanionUrl))
        {
            var problem = CheckCompanionUrl(config.CompanionUrl);
            if (problem is not null)
            {
                errors.Add(problem);
            }
        }

        if (!string.IsNullOrWhiteSpace(config.ExpectedCompanionVersion)
            && !CompanionVersion.TryParse(config.ExpectedCompanionVersion, out _))
        {
            errors.Add("The expected companion version must look like 1.2.3.");
        }

        if (config.CacheDays < 1 || config.CacheDays > MaxCacheDays)
        {
            errors.Add($"Cache days must be between 1 and {MaxCacheDays}.");
        }

        return errors;
    }

    /// <summary>Checks a companion address: <c>https://</c>, or <c>http://</c> only for a loopback host or a
    /// single-label host (a Compose service name on a private network). No user name, password, query or fragment.</summary>
    /// <param name="value">The address as typed.</param>
    /// <returns>The problem, or <c>null</c> when the address is fine.</returns>
    public static string? CheckCompanionUrl(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
        {
            return "The companion address must be a full address, such as https://companion.example.test.";
        }

        if (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
        {
            return "The companion address can't carry a user name, password, query or fragment; put the token in its own field.";
        }

        if (uri.Scheme == Uri.UriSchemeHttps)
        {
            return null;
        }

        if (uri.Scheme == Uri.UriSchemeHttp && IsPrivateName(uri))
        {
            return null;
        }

        return uri.Scheme == Uri.UriSchemeHttp
            ? "The companion address must use https://, unless it is this machine or a container name on a private network."
            : "The companion address must use https://.";
    }

    private static bool IsPrivateName(Uri uri)
    {
        if (uri.IsLoopback)
        {
            return true;
        }

        // A single-label name (no dots) is a container or service name that only resolves on a private network.
        return uri.HostNameType == UriHostNameType.Dns && !uri.Host.Contains('.', StringComparison.Ordinal)
            && !IPAddress.TryParse(uri.Host, out _);
    }
}
