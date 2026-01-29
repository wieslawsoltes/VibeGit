using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Specialized;
using Avalonia.Input.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.App.Models;
using Ledger.Core;

namespace Ledger.App.ViewModels;

public sealed partial class StandupNotesPanelViewModel : ObservableObject, IDisposable
{
    private readonly PluginComponentContext _context;
    private CancellationTokenSource? _copyTokenSource;

    public StandupNotesPanelViewModel(PluginComponentContext context)
    {
        _context = context;
        SelectedDate = DateTime.Today;
        _context.ViewModel.Commits.CollectionChanged += OnDataChanged;
        _context.ViewModel.PullRequests.CollectionChanged += OnDataChanged;
        _context.ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        UpdateFromContext();
    }

    public PluginComponentContext Context => _context;

    public ObservableCollection<StandupCommitEntry> Commits { get; } = new();

    public ObservableCollection<PullRequestInfo> OpenPullRequests { get; } = new();

    [ObservableProperty]
    private DateTime _selectedDate;

    [ObservableProperty]
    private string _dateDisplay = string.Empty;

    [ObservableProperty]
    private bool _isToday;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _standupNotes = string.Empty;

    [ObservableProperty]
    private bool _copied;

    public int CommitCount => Commits.Count;

    public int OpenPullRequestCount => OpenPullRequests.Count;

    public bool HasCommits => Commits.Count > 0;

    public bool CanGoForward => !IsToday;

    public string CopyLabel => Copied ? "Copied!" : "Copy";

    public string? RepoPath => _context.ViewModel.RepoPath;

    partial void OnSelectedDateChanged(DateTime value)
    {
        UpdateFromContext();
    }

    partial void OnCopiedChanged(bool value)
    {
        OnPropertyChanged(nameof(CopyLabel));
    }

    public void GoToPreviousDay()
    {
        SelectedDate = SelectedDate.AddDays(-1);
    }

    public void GoToNextDay()
    {
        var next = SelectedDate.AddDays(1);
        if (next.Date <= DateTime.Today)
        {
            SelectedDate = next;
        }
    }

    public void GoToToday()
    {
        SelectedDate = DateTime.Today;
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        IsLoading = true;
        try
        {
            await _context.ViewModel.RefreshAsync(cancellationToken);
        }
        finally
        {
            IsLoading = false;
            UpdateFromContext();
        }
    }

    public async Task CopyAsync(IClipboard? clipboard)
    {
        if (clipboard is null)
        {
            return;
        }

        await clipboard.SetTextAsync(StandupNotes);
        SetCopied();
    }

    public void Dispose()
    {
        _context.ViewModel.Commits.CollectionChanged -= OnDataChanged;
        _context.ViewModel.PullRequests.CollectionChanged -= OnDataChanged;
        _context.ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _copyTokenSource?.Cancel();
    }

    private void OnDataChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateFromContext();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.RepoPath))
        {
            OnPropertyChanged(nameof(RepoPath));
        }
    }

    private void UpdateFromContext()
    {
        UpdateDateHeader();
        UpdateCommitList();
        UpdatePullRequests();
        BuildStandupNotes();
        OnPropertyChanged(nameof(CommitCount));
        OnPropertyChanged(nameof(OpenPullRequestCount));
        OnPropertyChanged(nameof(HasCommits));
        OnPropertyChanged(nameof(CanGoForward));
    }

    private void UpdateDateHeader()
    {
        IsToday = SelectedDate.Date == DateTime.Today;
        DateDisplay = SelectedDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture);
    }

    private void UpdateCommitList()
    {
        Commits.Clear();
        var selected = SelectedDate.Date;
        foreach (var commit in _context.ViewModel.Commits)
        {
            var commitDate = commit.Date.LocalDateTime.Date;
            if (commitDate != selected)
            {
                continue;
            }

            Commits.Add(new StandupCommitEntry(
                commit.ShortHash,
                commit.Subject,
                commit.Date.LocalDateTime.ToString("HH:mm", CultureInfo.InvariantCulture)));
        }
    }

    private void UpdatePullRequests()
    {
        OpenPullRequests.Clear();
        foreach (var pr in _context.ViewModel.PullRequests.Where(pr => !pr.IsDraft))
        {
            OpenPullRequests.Add(pr);
        }
    }

    private void BuildStandupNotes()
    {
        var builder = new StringBuilder();
        var label = IsToday
            ? "Today"
            : SelectedDate.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);

        builder.AppendLine($"## Standup Notes - {label}");
        builder.AppendLine();

        builder.AppendLine($"### {(IsToday ? "Yesterday" : "Work Done")}");
        builder.AppendLine();
        if (Commits.Count > 0)
        {
            var unique = Commits
                .Select(commit => commit.Message)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .Distinct(StringComparer.OrdinalIgnoreCase);
            foreach (var message in unique)
            {
                builder.AppendLine($"- {message}");
            }
        }
        else
        {
            builder.AppendLine("- No commits found for this day");
        }

        builder.AppendLine();
        builder.AppendLine("### Open Pull Requests");
        builder.AppendLine();
        if (OpenPullRequests.Count > 0)
        {
            foreach (var pr in OpenPullRequests)
            {
                var status = pr.ReviewDecision switch
                {
                    "APPROVED" => "(Approved)",
                    "CHANGES_REQUESTED" => "(Changes Requested)",
                    _ => "(Pending Review)"
                };
                builder.AppendLine($"- #{pr.Number}: {pr.Title} {status}");
            }
        }
        else
        {
            builder.AppendLine("- No open pull requests");
        }

        builder.AppendLine();
        builder.AppendLine("### Today's Plan");
        builder.AppendLine();
        builder.AppendLine("- [Add your tasks for today]");

        builder.AppendLine();
        builder.AppendLine("### Blockers");
        builder.AppendLine();
        builder.AppendLine("- None");

        StandupNotes = builder.ToString();
    }

    private void SetCopied()
    {
        Copied = true;
        _copyTokenSource?.Cancel();
        var source = new CancellationTokenSource();
        _copyTokenSource = source;
        _ = ClearCopiedAsync(source.Token);
    }

    private async Task ClearCopiedAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(2), token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        if (!token.IsCancellationRequested)
        {
            Copied = false;
        }
    }
}

public sealed record StandupCommitEntry(string ShortHash, string Message, string TimeDisplay);
