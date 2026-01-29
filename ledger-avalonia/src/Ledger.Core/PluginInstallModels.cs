using System;

namespace Ledger.Core;

public enum PluginInstallSourceType
{
    Builtin,
    Github,
    Url,
    Npm
}

public sealed record PluginInstallSource(
    PluginInstallSourceType Type,
    string Location);

public sealed record InstalledPlugin(
    PluginManifest Manifest,
    PluginInstallSource Source,
    DateTimeOffset InstalledAt,
    DateTimeOffset UpdatedAt);
