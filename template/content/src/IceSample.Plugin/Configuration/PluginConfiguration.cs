using MediaBrowser.Model.Plugins;

namespace IceSample.Plugin.Configuration;

/// <summary>The plug-in's settings, saved by Jellyfin as XML in its plug-in configuration folder.</summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Gets or sets the companion container's address, such as <c>https://companion.example.test</c>, or
    /// <c>http://icesample-companion:8080</c> on a private Compose network. Empty: no companion.</summary>
    public string CompanionUrl { get; set; } = string.Empty;

    /// <summary>Gets or sets the token sent to the companion as <c>Authorization: Bearer</c>. Never shown back on the
    /// settings page once saved.</summary>
    public string CompanionToken { get; set; } = string.Empty;

    /// <summary>Gets or sets the companion version this plug-in expects (<c>X.Y.Z</c>). Empty: the plug-in's own
    /// version.</summary>
    public string ExpectedCompanionVersion { get; set; } = string.Empty;

    /// <summary>Gets or sets how many days the scheduled task keeps cache files.</summary>
    public int CacheDays { get; set; } = 7;
}
