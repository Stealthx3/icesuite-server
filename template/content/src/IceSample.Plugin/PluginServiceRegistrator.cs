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
        serviceCollection.AddHttpClient(CompanionClient.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10))
            // Never follow a redirect: the bearer token must not be carried to another address. A redirect answer
            // shows as an unhealthy companion instead.
            .ConfigurePrimaryHttpMessageHandler(CreateCompanionHandler);
        serviceCollection.AddSingleton<CompanionClient>();
    }

    /// <summary>The companion client's primary handler: no automatic redirects.</summary>
    /// <returns>The handler.</returns>
    internal static HttpMessageHandler CreateCompanionHandler() => new SocketsHttpHandler { AllowAutoRedirect = false };
}
