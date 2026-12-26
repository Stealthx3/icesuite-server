using IceSample.Plugin.Configuration;

namespace IceSample.Plugin.Tests;

public class ConfigurationValidatorTests
{
    [Theory]
    [InlineData("https://companion.example.test")]
    [InlineData("https://companion.example.test:8443/base/")]
    [InlineData("http://localhost:8080")]
    [InlineData("http://127.0.0.1:8080")]
    [InlineData("http://[::1]:8080")]
    [InlineData("http://icesample-companion:8080")]
    public void Accepts_https_and_private_http(string url)
    {
        Assert.Null(ConfigurationValidator.CheckCompanionUrl(url));
    }

    [Theory]
    [InlineData("http://companion.example.test")]
    [InlineData("http://192.0.2.10:8080")]
    [InlineData("ftp://companion.example.test")]
    [InlineData("companion.example.test")]
    [InlineData("https://user:secret@companion.example.test")]
    [InlineData("https://companion.example.test/?token=abc")]
    [InlineData("https://companion.example.test/#x")]
    public void Refuses_public_http_and_odd_addresses(string url)
    {
        Assert.NotNull(ConfigurationValidator.CheckCompanionUrl(url));
    }

    [Fact]
    public void Defaults_are_valid()
    {
        Assert.Empty(ConfigurationValidator.Validate(new PluginConfiguration()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public void Refuses_cache_days_out_of_range(int days)
    {
        var errors = ConfigurationValidator.Validate(new PluginConfiguration { CacheDays = days });
        Assert.Single(errors);
    }

    [Fact]
    public void Refuses_an_expected_version_that_is_not_xyz()
    {
        var errors = ConfigurationValidator.Validate(new PluginConfiguration { ExpectedCompanionVersion = "latest" });
        Assert.Single(errors);
    }
}
