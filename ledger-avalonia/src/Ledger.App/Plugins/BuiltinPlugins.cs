using Ledger.Core;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ledger.App.Plugins;

public static class BuiltinPlugins
{
    public static IReadOnlyList<IPlugin> Create() => new IPlugin[]
    {
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.team-dashboard",
                Name: "Team Dashboard",
                Version: "1.0.0",
                Type: PluginType.App,
                Permissions: new[] { PluginPermission.GitRead, PluginPermission.Notifications },
                Description: "Monitor team activity, PR status, and contributor stats.",
                Author: "Ledger Team",
                Homepage: "https://github.com/ledger/plugins/team-dashboard",
                Icon: "users",
                IconTooltip: "Team Dashboard",
                IconOrder: 1,
                Component: "TeamDashboardApp",
                Navigation: new[]
                {
                    new PluginNavItem("overview", "Overview", "layout-dashboard"),
                    new PluginNavItem("activity", "Activity", "activity"),
                    new PluginNavItem("reviews", "Reviews", "git-pull-request"),
                    new PluginNavItem("contributors", "Contributors", "users"),
                    new PluginNavItem("branches", "Branches", "git-branch")
                },
                Settings: new[]
                {
                    new PluginSetting("staleBranchDays", "Stale branch threshold (days)", PluginSettingType.Number, "Mark branches as stale after this many days.", "14"),
                    new PluginSetting("excludeBots", "Exclude bots from stats", PluginSettingType.Boolean, "Filter out bot accounts from contributor stats.", "true")
                },
                Commands: new[]
                {
                    new PluginCommand("ledger.team-dashboard.refresh", "Refresh Dashboard", "Reload all team statistics", "Cmd+Shift+D")
                })),
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.ai-review",
                Name: "AI Review",
                Version: "0.9.0",
                Type: PluginType.App,
                Permissions: new[] { PluginPermission.GitRead, PluginPermission.Network },
                Description: "AI-assisted code review, summaries, and change insights.",
                Author: "Ledger Labs",
                Homepage: "https://github.com/ledger/plugins/ai-review",
                Icon: "sparkles",
                IconTooltip: "AI Review",
                IconOrder: 2,
                Component: "AIReviewApp",
                Navigation: new[]
                {
                    new PluginNavItem("queue", "Queue", "inbox"),
                    new PluginNavItem("insights", "Insights", "activity")
                },
                Settings: new[]
                {
                    new PluginSetting("model", "Default model", PluginSettingType.String, "Model name to use for analysis.", "claude-3.5"),
                    new PluginSetting("maxTokens", "Max tokens", PluginSettingType.Number, "Token budget per review.", "2048")
                })),
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.agent-inbox",
                Name: "Agent Inbox",
                Version: "0.8.0",
                Type: PluginType.App,
                Permissions: new[] { PluginPermission.Network, PluginPermission.Notifications },
                Description: "Inbox for agent events and automated summaries.",
                Author: "Ledger Labs",
                Homepage: "https://github.com/ledger/plugins/agent-inbox",
                Icon: "inbox",
                IconTooltip: "Agent Inbox",
                IconOrder: 3,
                Component: "AgentEventsInboxApp")),
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.repo-manager",
                Name: "Repository Manager",
                Version: "1.0.0",
                Type: PluginType.Panel,
                Permissions: new[] { PluginPermission.GitRead, PluginPermission.FsRead },
                Description: "Switch, add, and remove repositories quickly.",
                Author: "Ledger Team",
                Homepage: "https://github.com/ledger/plugins/repo-manager",
                Icon: "folder-git-2",
                IconTooltip: "Repository Manager",
                PanelTitle: "Repository Manager",
                PanelSize: "large",
                PanelPosition: "right",
                PanelAllowMultiple: false,
                PanelClosable: true,
                Component: "RepositoryManagerPanel")),
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.pr-review-queue",
                Name: "PR Review Queue",
                Version: "1.1.0",
                Type: PluginType.Panel,
                Permissions: new[] { PluginPermission.GitRead },
                Description: "Prioritize and triage open pull requests.",
                Author: "Ledger Team",
                Homepage: "https://github.com/ledger/plugins/pr-review-queue",
                Icon: "git-pull-request",
                IconTooltip: "PR Review Queue",
                PanelTitle: "PR Review Queue",
                PanelSize: "large",
                PanelPosition: "center",
                PanelAllowMultiple: true,
                PanelClosable: true,
                Component: "PRReviewQueuePanel")),
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.ai-chat",
                Name: "AI Chat",
                Version: "0.7.0",
                Type: PluginType.Panel,
                Permissions: new[] { PluginPermission.Network },
                Description: "Chat with AI about your repository.",
                Author: "Ledger Labs",
                Homepage: "https://github.com/ledger/plugins/ai-chat",
                Icon: "message-square",
                IconTooltip: "AI Chat",
                PanelTitle: "AI Assistant",
                PanelSize: "small",
                PanelPosition: "right",
                PanelAllowMultiple: false,
                PanelClosable: true,
                Component: "AIChatPanel")),
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.standup-notes",
                Name: "Standup Notes",
                Version: "1.0.0",
                Type: PluginType.Panel,
                Permissions: new[] { PluginPermission.GitRead, PluginPermission.Clipboard, PluginPermission.Notifications },
                Description: "Quick daily standup notes with auto-populated git activity.",
                Author: "Ledger Team",
                Homepage: "https://github.com/ledger/plugins/standup-notes",
                Icon: "file-text",
                IconTooltip: "Standup Notes",
                PanelTitle: "Daily Standup",
                PanelSize: "medium",
                PanelPosition: "center",
                PanelAllowMultiple: false,
                PanelClosable: true,
                PanelShortcut: "Cmd+Shift+S",
                Component: "StandupNotesPanel",
                Settings: new[]
                {
                    new PluginSetting(
                        "template",
                        "Note template",
                        PluginSettingType.Select,
                        Options: new[]
                        {
                            new PluginSettingOption("Standard (Yesterday/Today/Blockers)", "standard"),
                            new PluginSettingOption("Compact", "compact"),
                            new PluginSettingOption("Detailed", "detailed")
                        },
                        DefaultValue: "standard"),
                    new PluginSetting(
                        "autoPopulate",
                        "Auto-populate yesterday",
                        PluginSettingType.Boolean,
                        "Fill in yesterday section from git history.",
                        "true"),
                    new PluginSetting(
                        "includeStats",
                        "Include statistics",
                        PluginSettingType.Boolean,
                        "Add commit and PR counts to notes.",
                        "true"),
                    new PluginSetting(
                        "reminder",
                        "Daily reminder",
                        PluginSettingType.Boolean,
                        "Show notification to fill standup notes.",
                        "false"),
                    new PluginSetting(
                        "reminderTime",
                        "Reminder time",
                        PluginSettingType.String,
                        DefaultValue: "09:00")
                },
                Commands: new[]
                {
                    new PluginCommand("ledger.standup-notes.open", "Open Standup Notes", "Open the standup notes panel", "Cmd+Shift+S"),
                    new PluginCommand("ledger.standup-notes.copy", "Copy Standup to Clipboard", "Copy today's standup notes to clipboard")
                })),
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.branch-health",
                Name: "Branch Health",
                Version: "0.6.0",
                Type: PluginType.Widget,
                Permissions: new[] { PluginPermission.GitRead },
                Description: "Inline branch health indicators.",
                Author: "Ledger Labs",
                Homepage: "https://github.com/ledger/plugins/branch-health",
                Icon: "activity",
                IconTooltip: "Branch Health",
                Component: "BranchHealthWidget",
                WidgetSlots: new[] { "branch-list-item" })),
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.commit-suggester",
                Name: "Commit Suggester",
                Version: "0.5.0",
                Type: PluginType.Widget,
                Permissions: new[] { PluginPermission.GitRead },
                Description: "AI commit message suggestions.",
                Author: "Ledger Labs",
                Homepage: "https://github.com/ledger/plugins/commit-suggester",
                Icon: "sparkles",
                IconTooltip: "Commit Suggester",
                Component: "CommitSuggesterWidget",
                WidgetSlots: new[] { "commit-panel-header", "staging-panel-footer" })),
        new ManifestOnlyPlugin(
            new PluginManifest(
                Id: "ledger.auto-fetch",
                Name: "Auto Fetch",
                Version: "0.4.0",
                Type: PluginType.Service,
                Permissions: new[] { PluginPermission.GitRead, PluginPermission.Network },
                Description: "Fetch remotes on an interval in the background.",
                Author: "Ledger Team",
                Homepage: "https://github.com/ledger/plugins/auto-fetch",
                Icon: "zap",
                IconTooltip: "Auto Fetch"))
    };
}

internal sealed class ManifestOnlyPlugin : IPlugin
{
    public ManifestOnlyPlugin(PluginManifest manifest)
    {
        Manifest = manifest;
    }

    public PluginManifest Manifest { get; }

    public Task ActivateAsync(PluginContext context, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task DeactivateAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
