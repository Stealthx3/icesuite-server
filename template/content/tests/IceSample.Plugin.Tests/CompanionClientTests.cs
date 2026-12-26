using System.Net;
using System.Text;
using IceSample.Plugin.Companion;
using IceSample.Plugin.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace IceSample.Plugin.Tests;

public class CompanionClientTests
{
    private static readonly Version PluginVersion = new(1, 2, 0, 3);

    private static (CompanionClient Client, FakeHandler Handler) Make(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new FakeHandler(respond);
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(CompanionClient.HttpClientName).Returns(_ => new HttpClient(handler, disposeHandler: false));
        return (new CompanionClient(factory, NullLogger<CompanionClient>.Instance), handler);
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static PluginConfiguration Config(string url = "https://companion.example.test", string token = "t0ken", string expected = "") =>
        new() { CompanionUrl = url, CompanionToken = token, ExpectedCompanionVersion = expected };

    [Fact]
    public async Task Not_configured_without_an_address()
    {
        var (client, handler) = Make(_ => throw new InvalidOperationException("no call expected"));
        var status = await client.CheckAsync(Config(url: ""), PluginVersion, TestContext.Current.CancellationToken);
        Assert.Equal(CompanionState.NotConfigured, status.State);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Invalid_address_is_never_called()
    {
        var (client, handler) = Make(_ => throw new InvalidOperationException("no call expected"));
        var status = await client.CheckAsync(Config(url: "http://companion.example.test"), PluginVersion, TestContext.Current.CancellationToken);
        Assert.Equal(CompanionState.InvalidAddress, status.State);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Ok_when_healthy_and_versions_match_and_sends_the_bearer_token()
    {
        var (client, handler) = Make(r => r.RequestUri!.AbsolutePath.EndsWith("/version", StringComparison.Ordinal)
            ? Json("{\"version\":\"1.2.7\"}")
            : new HttpResponseMessage(HttpStatusCode.OK));
        var status = await client.CheckAsync(Config(url: "https://companion.example.test/base"), PluginVersion, TestContext.Current.CancellationToken);
        Assert.Equal(CompanionState.Ok, status.State);
        Assert.True(status.Ok);
        Assert.Equal("1.2.0", status.ExpectedVersion);
        Assert.Equal(
            new[] { "https://companion.example.test/base/health", "https://companion.example.test/base/version" },
            handler.Requests.Select(r => r.Uri));
        Assert.All(handler.Requests, r => Assert.Equal("Bearer t0ken", r.Authorization));
    }

    [Fact]
    public async Task Version_mismatch_against_the_expected_setting()
    {
        var (client, _) = Make(r => r.RequestUri!.AbsolutePath.EndsWith("/version", StringComparison.Ordinal)
            ? Json("{\"version\":\"2.0.0\"}")
            : new HttpResponseMessage(HttpStatusCode.OK));
        var status = await client.CheckAsync(Config(expected: "1.4.0"), PluginVersion, TestContext.Current.CancellationToken);
        Assert.Equal(CompanionState.VersionMismatch, status.State);
        Assert.Equal("2.0.0", status.CompanionVersion);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, CompanionState.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, CompanionState.Unauthorized)]
    [InlineData(HttpStatusCode.ServiceUnavailable, CompanionState.Unhealthy)]
    public async Task Health_failures(HttpStatusCode code, CompanionState expected)
    {
        var (client, handler) = Make(_ => new HttpResponseMessage(code));
        var status = await client.CheckAsync(Config(), PluginVersion, TestContext.Current.CancellationToken);
        Assert.Equal(expected, status.State);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Unreachable_when_the_connection_fails()
    {
        var (client, _) = Make(_ => throw new HttpRequestException("connection refused"));
        var status = await client.CheckAsync(Config(), PluginVersion, TestContext.Current.CancellationToken);
        Assert.Equal(CompanionState.Unreachable, status.State);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"version\":\"latest\"}")]
    [InlineData("{}")]
    public async Task Unhealthy_when_the_version_answer_is_bad(string body)
    {
        var (client, _) = Make(r => r.RequestUri!.AbsolutePath.EndsWith("/version", StringComparison.Ordinal)
            ? Json(body)
            : new HttpResponseMessage(HttpStatusCode.OK));
        var status = await client.CheckAsync(Config(), PluginVersion, TestContext.Current.CancellationToken);
        Assert.Equal(CompanionState.Unhealthy, status.State);
    }

    [Fact]
    public async Task No_authorization_header_without_a_token()
    {
        var (client, handler) = Make(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        await client.CheckAsync(Config(token: ""), PluginVersion, TestContext.Current.CancellationToken);
        Assert.Null(handler.Requests.Single().Authorization);
    }

    internal sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(string Uri, string? Authorization)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!.ToString(), request.Headers.Authorization?.ToString()));
            return Task.FromResult(respond(request));
        }
    }
}
