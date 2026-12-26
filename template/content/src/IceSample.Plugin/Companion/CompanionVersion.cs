using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

namespace IceSample.Plugin.Companion;

/// <summary>A companion or plug-in version, <c>X.Y.Z</c> with an optional pre-release or build suffix. A four-part
/// plug-in version (<c>X.Y.Z.N</c>, as Jellyfin shows it) is read as <c>X.Y.Z</c>.</summary>
/// <param name="Major">The major version.</param>
/// <param name="Minor">The minor version.</param>
/// <param name="Patch">The patch version.</param>
public sealed partial record CompanionVersion(int Major, int Minor, int Patch)
{
    /// <summary>Reads a version.</summary>
    /// <param name="value">Such as <c>1.2.3</c>, <c>v1.2.3-beta.4</c> or <c>1.2.3.104</c>.</param>
    /// <param name="version">The version read, when the result is <c>true</c>.</param>
    /// <returns>Whether <paramref name="value"/> is a version.</returns>
    public static bool TryParse(string? value, [NotNullWhen(true)] out CompanionVersion? version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var m = VersionPattern().Match(value.Trim());
        if (!m.Success)
        {
            return false;
        }

        version = new CompanionVersion(
            int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
            int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
            int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture));
        return true;
    }

    /// <summary>Whether the two sides work together: the same major and minor version. A patch or pre-release
    /// difference is not a mismatch.</summary>
    /// <param name="other">The other side's version.</param>
    /// <returns><c>true</c> when they match.</returns>
    public bool IsCompatibleWith(CompanionVersion other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Major == other.Major && Minor == other.Minor;
    }

    /// <inheritdoc />
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}");

    [GeneratedRegex(@"^v?(\d{1,9})\.(\d{1,9})\.(\d{1,9})(?:\.\d{1,9})?(?:[-+][0-9A-Za-z.+-]*)?$")]
    private static partial Regex VersionPattern();
}
