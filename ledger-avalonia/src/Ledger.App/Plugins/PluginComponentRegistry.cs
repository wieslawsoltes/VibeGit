using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Ledger.App.Models;
using Ledger.App.ViewModels;
using Ledger.App.Views.Plugins;

namespace Ledger.App.Plugins;

public static class PluginComponentRegistry
{
    private static readonly IReadOnlyDictionary<string, Func<PluginComponentContext, Control>> Components =
        new Dictionary<string, Func<PluginComponentContext, Control>>(StringComparer.OrdinalIgnoreCase)
        {
            ["TeamDashboardApp"] = context => new TeamDashboardAppView { DataContext = context },
            ["AIReviewApp"] = context => new AiReviewAppView { DataContext = context },
            ["AgentEventsInboxApp"] = context => new AgentEventsInboxAppView { DataContext = context },
            ["RepositoryManagerPanel"] = context => new RepositoryManagerPanelView { DataContext = context },
            ["PRReviewQueuePanel"] = context => new PrReviewQueuePanelView { DataContext = context },
            ["AIChatPanel"] = context => new AiChatPanelView { DataContext = context },
            ["StandupNotesPanel"] = context => new StandupNotesPanelView { DataContext = new StandupNotesPanelViewModel(context) },
            ["BranchHealthWidget"] = context => new BranchHealthWidgetView { DataContext = context },
            ["CommitSuggesterWidget"] = context => new CommitSuggesterWidgetView { DataContext = context }
        };

    public static Control? Create(string? componentId, PluginComponentContext context)
    {
        if (string.IsNullOrWhiteSpace(componentId))
        {
            return null;
        }

        return Components.TryGetValue(componentId, out var factory)
            ? factory(context)
            : null;
    }
}
