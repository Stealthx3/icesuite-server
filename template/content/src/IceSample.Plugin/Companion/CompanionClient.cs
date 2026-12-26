using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IceSample.Plugin.Configuration;
using Microsoft.Extensions.Logging;

namespace IceSample.Plugin.Companion;

/// <summary>The link to a companion container beside Jellyfin (a sidecar, a fetcher, a service of the same project).
/// Three settings (address, token, expected version) and two calls: <c>GET /health</c>, which answers 2xx when the
/// companion is ready, and <c>GET /version</c>, which answers <c>{"version": "X.Y.Z"}</c>. The token goes as
/// <c>Authorization: Bearer</c>.</summary>
public class CompanionClient
{
    /// <summary>The name of the <see cref="HttpClient"/> this class asks the factory for.</summary>
    public const string HttpClientName = "IceSample.Companion";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<CompanionClient> _logger;

    /// <summary>Initializes a new instance of the <see cref="CompanionClient"/> class.</summary>
    /// <param name="httpClientFactory">Jellyfin's HTTP client factory.</param>
    /// <param name="logger">The logger.</param>
    public CompanionClient(IHttpClientFactory httpClientFactory, ILogger<CompanionClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <summary>Checks the companion's health, then its version.</summary>
    /// <param name="config">The plug-in's settings.</param>
    /// <param name="pluginVersion">The plug-in's own version, used when no expected version is set.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>The companion's state, with a sentence for the settings page.</returns>
    public async Task<CompanionStatus> CheckAsync(PluginConfiguration config, Version pluginVersion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(pluginVersion);

        var expectedText = string.IsNullOrWhiteSpace(config.ExpectedCompanionVersion)
            ? $"{pluginVersion.Major}.{pluginVersion.Minor}.{Math.Max(pluginVersion.Build, 0)}"
            : config.ExpectedCompanionVersion.Trim();

        if (string.IsNullOrWhiteSpace(config.CompanionUrl))
        {
            return new CompanionStatus(CompanionState.NotConfigured, "No companion address is set.", null, expectedText);
        }

        var problem = ConfigurationValidator.CheckCompanionUrl(config.CompanionUrl);
        if (problem is not null)
        {
            return new CompanionStatus(CompanionState.InvalidAddress, problem, null, expectedText);
        }

        var baseUri = new Uri(config.CompanionUrl.Trim().TrimEnd('/') + "/");
        var client = _httpClientFactory.CreateClient(HttpClientName);

        try
        {
            using (var health = await SendAsync(client, new Uri(baseUri, "health"), config.CompanionToken, cancellationToken).ConfigureAwait(false))
            {
                if (health.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    return new CompanionStatus(CompanionState.Unauthorized, "The companion refused the token.", null, expectedText);
                }

                if (!health.IsSuccessStatusCode)
                {
                    return new CompanionStatus(CompanionState.Unhealthy, $"The companion's health check failed ({(int)health.StatusCode}).", null, expectedText);
                }
            }

            using var versionResponse = await SendAsync(client, new Uri(baseUri, "version"), config.CompanionToken, cancellationToken).ConfigureAwait(false);
            if (!versionResponse.IsSuccessStatusCode)
            {
                return new CompanionStatus(CompanionState.Unhealthy, $"The companion didn't report its version ({(int)versionResponse.StatusCode}).", null, expectedText);
            }

            var body = await versionResponse.Content.ReadFromJsonAsync<VersionBody>(cancellationToken).ConfigureAwait(false);
            var reported = body?.Version;
            if (!CompanionVersion.TryParse(reported, out var companionVersion))
            {
                return new CompanionStatus(CompanionState.Unhealthy, "The companion reported a version that isn't X.Y.Z.", reported, expectedText);
            }

            if (!CompanionVersion.TryParse(expectedText, out var expected) || !companionVersion.IsCompatibleWith(expected))
            {
                return new CompanionStatus(
                    CompanionState.VersionMismatch,
                    $"The companion is version {companionVersion}, but this plug-in expects {expectedText}. Update whichever is older.",
                    reported,
                    expectedText);
            }

            return new CompanionStatus(CompanionState.Ok, $"The companion is healthy (version {companionVersion}).", reported, expectedText);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("Companion at {Address} is unreachable: {Reason}", baseUri.GetLeftPart(UriPartial.Authority), ex.Message);
            return new CompanionStatus(CompanionState.Unreachable, "The companion didn't answer. Check its address and that it is running.", null, expectedText);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new CompanionStatus(CompanionState.Unreachable, "The companion didn't answer in time.", null, expectedText);
        }
        catch (JsonException)
        {
            return new CompanionStatus(CompanionState.Unhealthy, "The companion's version answer wasn't JSON.", null, expectedText);
        }
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, Uri uri, string token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
    }

    private sealed class VersionBody
    {
        [JsonPropertyName("version")]
        public string? Version { get; set; }
    }
}
