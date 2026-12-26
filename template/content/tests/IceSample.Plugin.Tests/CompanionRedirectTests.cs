using System.Net;
using IceSample.Plugin.Companion;
using IceSample.Plugin.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace IceSample.Plugin.Tests;

public class CompanionRedirectTests
{
    [Fact]
    public void The_registered_companion_client_never_follows_redirects()
    {
        var services = new ServiceCollection();
        new PluginServiceRegistrator().RegisterServices(services, null!);
        using var provider = services.BuildServiceProvider();
        var handler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(CompanionClient.HttpClientName);

        HttpMessageHandler? current = handler;
        while (current is DelegatingHandler d)
        {
            current = d.InnerHandler;
        }

        var primary = Assert.IsType<SocketsHttpHandler>(current);
        Assert.False(primary.AllowAutoRedirect);
    }

    [Fact]
    public async Task A_redirect_is_unhealthy_and_the_token_goes_nowhere_else()
    {
        var handler = new CompanionClientTests.FakeHandler(_ =>
        {
            var r = new HttpResponseMessage(HttpStatusCode.Found);
            r.Headers.Location = new Uri("https://elsewhere.example.test/health");
            return r;
        });
        var factory = Substitute.For<IHttpClientFactory>();
        // The fake answers like a server that redirects (a client that followed would send a second request).
        factory.CreateClient(CompanionClient.HttpClientName).Returns(_ => new HttpClient(handler, disposeHandler: false));
        var client = new CompanionClient(factory, NullLogger<CompanionClient>.Instance);

        var status = await client.CheckAsync(
            new PluginConfiguration { CompanionUrl = "https://companion.example.test", CompanionToken = "t0ken" },
            new Version(1, 0, 0, 1),
            TestContext.Current.CancellationToken);

        Assert.Equal(CompanionState.Unhealthy, status.State);
        var only = Assert.Single(handler.Requests);
        Assert.Equal("https://companion.example.test/health", only.Uri);
    }
}
