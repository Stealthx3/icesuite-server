using System.Reflection;

namespace IceSample.Plugin.Tests;

public class PluginPageTests
{
    [Fact]
    public void The_settings_page_is_embedded_and_names_the_plugin_id()
    {
        var assembly = typeof(Plugin).Assembly;
        var name = "IceSample.Plugin.Configuration.configPage.html";
        using var stream = assembly.GetManifestResourceStream(name);
        Assert.NotNull(stream);
        using var reader = new StreamReader(stream);
        var html = reader.ReadToEnd();
        Assert.Contains(Plugin.PluginId.ToString(), html, StringComparison.Ordinal);
    }

    [Fact]
    public void The_assembly_version_is_four_part_from_the_icesuite_version()
    {
        var version = typeof(Plugin).Assembly.GetName().Version!;
        var informational = typeof(Plugin).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var m = System.Text.RegularExpressions.Regex.Match(informational, @"^(\d+)\.(\d+)\.(\d+)-(alpha|beta)\.(\d+)$");
        Assert.True(m.Success, informational);
        var n = int.Parse(m.Groups[5].Value, System.Globalization.CultureInfo.InvariantCulture);
        var fourth = m.Groups[4].Value == "alpha" ? n : 100 + n;
        Assert.Equal($"{m.Groups[1].Value}.{m.Groups[2].Value}.{m.Groups[3].Value}.{fourth}", version.ToString());
    }
}
