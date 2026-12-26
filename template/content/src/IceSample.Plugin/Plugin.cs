using System.Globalization;
using IceSample.Plugin.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace IceSample.Plugin;

/// <summary>The IceSample plug-in: its settings, its dashboard page and its identity.</summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    /// <summary>The plug-in's permanent ID. Never change it after the first release: Jellyfin keys settings and
    /// updates on it, and icesuite-release's catalog lists it as <c>formats.jellyfin.guid</c>.</summary>
    public static readonly Guid PluginId = Guid.Parse("89b5dbbc-44f1-4d51-ad64-fc7716807ade");

    /// <summary>Initializes a new instance of the <see cref="Plugin"/> class. Jellyfin creates it.</summary>
    /// <param name="applicationPaths">Jellyfin's paths.</param>
    /// <param name="xmlSerializer">Serializer for the settings file.</param>
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    /// <summary>Gets the running instance, once Jellyfin has created it.</summary>
    public static Plugin? Instance { get; private set; }

    /// <inheritdoc />
    public override string Name => "IceSample";

    /// <inheritdoc />
    public override Guid Id => PluginId;

    /// <inheritdoc />
    public override string Description => "An IceSuite plug-in for Jellyfin 12.";

    /// <summary>Gets the folder for this plug-in's own cache files (the scheduled task expires them).</summary>
    public string CacheFolder => Path.Combine(DataFolderPath, "cache");

    /// <inheritdoc />
    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = Name,
            EmbeddedResourcePath = string.Format(CultureInfo.InvariantCulture, "{0}.Configuration.configPage.html", GetType().Namespace),
        };
    }

    /// <summary>Saves new settings, refusing any that fail validation, so a bad address never reaches the file.</summary>
    /// <param name="configuration">The settings Jellyfin received from the dashboard page.</param>
    public override void UpdateConfiguration(BasePluginConfiguration configuration)
    {
        if (configuration is PluginConfiguration config)
        {
            var errors = ConfigurationValidator.Validate(config);
            if (errors.Count > 0)
            {
                throw new ArgumentException(string.Join(" ", errors), nameof(configuration));
            }
        }

        base.UpdateConfiguration(configuration);
    }
}
