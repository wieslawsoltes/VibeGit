using System;
using Avalonia.Controls;
using Ledger.App.Models;

namespace Ledger.App.Views.Plugins;

public partial class CommitSuggesterWidgetView : UserControl
{
    public CommitSuggesterWidgetView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        UpdateSuggestion();
    }

    private void UpdateSuggestion()
    {
        if (DataContext is not PluginComponentContext context)
        {
            SuggestionText.Text = "Add a commit message";
            return;
        }

        var summary = context.ViewModel.CommitSummary?.Trim();
        if (!string.IsNullOrWhiteSpace(summary))
        {
            SuggestionText.Text = summary;
            return;
        }

        if (context.ViewModel.Commits.Count > 0)
        {
            SuggestionText.Text = context.ViewModel.Commits[0].Subject;
            return;
        }

        SuggestionText.Text = "Describe your changes";
    }
}
