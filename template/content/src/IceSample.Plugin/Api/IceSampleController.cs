using System.Net.Mime;
using IceSample.Plugin.Companion;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace IceSample.Plugin.Api;

/// <summary>The plug-in's REST endpoints, behind Jellyfin's own authorization: send Jellyfin's current
/// <c>Authorization: MediaBrowser Token="…"</c> header (Jellyfin 12 removed the legacy one).</summary>
[ApiController]
[Route("IceSample")]
[Produces(MediaTypeNames.Application.Json)]
public class IceSampleController : ControllerBase
{
    private readonly CompanionClient _companion;

    /// <summary>Initializes a new instance of the <see cref="IceSampleController"/> class.</summary>
    /// <param name="companion">The companion link.</param>
    public IceSampleController(CompanionClient companion)
    {
        _companion = companion;
    }

    /// <summary>The plug-in's status, for any signed-in user.</summary>
    /// <response code="200">The plug-in's name and version, and whether a companion is set.</response>
    /// <response code="401">Not signed in.</response>
    /// <returns>The status.</returns>
    [HttpGet("Status")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<PluginStatus> GetStatus()
    {
        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            return Problem("The plug-in isn't loaded.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        return new PluginStatus(plugin.Name, plugin.Version.ToString(), !string.IsNullOrWhiteSpace(plugin.Configuration.CompanionUrl));
    }

    /// <summary>Checks the companion container (health, then version), for administrators only.</summary>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <response code="200">The companion's state.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Signed in, but not an administrator.</response>
    /// <returns>The companion's state.</returns>
    [HttpGet("Companion")]
    [Authorize(Policy = Policies.RequiresElevation)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CompanionStatus>> CheckCompanion(CancellationToken cancellationToken)
    {
        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            return Problem("The plug-in isn't loaded.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        return await _companion.CheckAsync(plugin.Configuration, plugin.Version, cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>The plug-in's status.</summary>
/// <param name="Name">The plug-in's name.</param>
/// <param name="Version">The plug-in's four-part version, as Jellyfin shows it.</param>
/// <param name="CompanionConfigured">Whether a companion address is set.</param>
public sealed record PluginStatus(string Name, string Version, bool CompanionConfigured);
