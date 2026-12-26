namespace IceSample.Plugin.Companion;

/// <summary>What the plug-in knows about its companion container. Every IceSuite plug-in shows the same states on
/// its settings page.</summary>
public enum CompanionState
{
    /// <summary>No companion address is set.</summary>
    NotConfigured,

    /// <summary>The address is set but not valid; the settings page explains why.</summary>
    InvalidAddress,

    /// <summary>The companion didn't answer (connection refused, name not found, timed out, TLS failed).</summary>
    Unreachable,

    /// <summary>The companion answered, but refused the token (401 or 403).</summary>
    Unauthorized,

    /// <summary>The companion answered, but its health check failed.</summary>
    Unhealthy,

    /// <summary>The companion is healthy, but its version doesn't match the expected one.</summary>
    VersionMismatch,

    /// <summary>The companion is healthy and its version matches.</summary>
    Ok,
}

/// <summary>The result of a companion check.</summary>
/// <param name="State">The overall state.</param>
/// <param name="Message">One plain-language sentence for the settings page.</param>
/// <param name="CompanionVersion">The version the companion reported, if it did.</param>
/// <param name="ExpectedVersion">The version the plug-in expected.</param>
public sealed record CompanionStatus(CompanionState State, string Message, string? CompanionVersion, string ExpectedVersion)
{
    /// <summary>Gets a value indicating whether the companion can be used (healthy, version matching).</summary>
    public bool Ok => State == CompanionState.Ok;
}
