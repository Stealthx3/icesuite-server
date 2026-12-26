using IceSample.Plugin.Companion;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace IceSample.Plugin;

/// <summary>Registers the plug-in's services with Jellyfin. Jellyfin finds this class in the plug-in's assembly.</summary>
public sealed class PluginServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddHttpClient(CompanionClient.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10));
        serviceCollection.AddSingleton<CompanionClient>();
    }
}
