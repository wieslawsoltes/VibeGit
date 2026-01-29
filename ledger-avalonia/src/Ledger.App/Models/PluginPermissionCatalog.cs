using Ledger.Core;
using System;
using System.Collections.Generic;

namespace Ledger.App.Models;

public sealed record PluginPermissionInfo(
    PluginPermission Permission,
    string Label,
    string Description,
    string Risk);

public static class PluginPermissionCatalog
{
    private static readonly IReadOnlyDictionary<PluginPermission, PluginPermissionInfo> Info =
        new Dictionary<PluginPermission, PluginPermissionInfo>
        {
            {
                PluginPermission.GitRead,
                new PluginPermissionInfo(
                    PluginPermission.GitRead,
                    "Git Read",
                    "Read repository data (branches, commits, status).",
                    "low")
            },
            {
                PluginPermission.GitWrite,
                new PluginPermissionInfo(
                    PluginPermission.GitWrite,
                    "Git Write",
                    "Perform git operations (checkout, commit, push, pull).",
                    "high")
            },
            {
                PluginPermission.FsRead,
                new PluginPermissionInfo(
                    PluginPermission.FsRead,
                    "File Read",
                    "Read files from your working tree.",
                    "medium")
            },
            {
                PluginPermission.FsWrite,
                new PluginPermissionInfo(
                    PluginPermission.FsWrite,
                    "File Write",
                    "Modify files in your working tree.",
                    "high")
            },
            {
                PluginPermission.Network,
                new PluginPermissionInfo(
                    PluginPermission.Network,
                    "Network",
                    "Access external services over the network.",
                    "medium")
            },
            {
                PluginPermission.Shell,
                new PluginPermissionInfo(
                    PluginPermission.Shell,
                    "Shell",
                    "Run commands in your shell.",
                    "high")
            },
            {
                PluginPermission.Clipboard,
                new PluginPermissionInfo(
                    PluginPermission.Clipboard,
                    "Clipboard",
                    "Read or write clipboard contents.",
                    "low")
            },
            {
                PluginPermission.Notifications,
                new PluginPermissionInfo(
                    PluginPermission.Notifications,
                    "Notifications",
                    "Display system notifications.",
                    "low")
            }
        };

    public static PluginPermissionInfo Get(PluginPermission permission)
    {
        return Info.TryGetValue(permission, out var entry)
            ? entry
            : new PluginPermissionInfo(permission, permission.ToString(), "Access requested.", "medium");
    }

    public static string GetLabel(PluginPermission permission) => Get(permission).Label;

    public static string GetDescription(PluginPermission permission) => Get(permission).Description;

    public static string GetRisk(PluginPermission permission) => Get(permission).Risk;
}
