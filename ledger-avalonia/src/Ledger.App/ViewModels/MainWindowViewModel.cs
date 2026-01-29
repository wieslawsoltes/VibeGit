using Avalonia;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.App.Services;
using Ledger.AI;
using Ledger.Core;
using Ledger.Git;
using Ledger.GitHub;
using Ledger.Insights;
using Ledger.Plugins;
using Ledger.Preview;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Ledger.App.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly ISettingsStore _settingsStore;
    private readonly IRepoSelectionService _repoSelectionService;
    private readonly GitReadService _gitReadService;
    private readonly GitWriteService _gitWriteService;
    private readonly GhService _ghService;
    private readonly AnalyticsService _analyticsService;
    private readonly MailmapService _mailmapService;
    private readonly ErdParserService _erdParserService;
    private readonly PreviewService _previewService;
    private readonly AiService _aiService;
    private readonly ThemeService _themeService;
    private readonly PluginHost _pluginHost;
    private readonly PluginRegistryService _pluginRegistryService;
    private readonly ILogger<MainWindowViewModel> _logger;
    private readonly Dictionary<string, HashSet<PluginPermission>> _pluginGrantedPermissions = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<string, string>> _pluginSettingValues = new(StringComparer.OrdinalIgnoreCase);
    private AiSettings _aiSettings = AiSettingsDefaults.Create();

    [ObservableProperty]
    private string? _repoPath;

    [ObservableProperty]
    private string? _switchingRepoPath;

    [ObservableProperty]
    private string? _selectedRecentRepo;

    [ObservableProperty]
    private RepoEntry? _selectedOpenRepo;

    [ObservableProperty]
    private RepoEntry? _selectedSiblingRepo;

    [ObservableProperty]
    private string _themePreference = "System";

    [ObservableProperty]
    private string _pluginEmptyMessage = "";

    [ObservableProperty]
    private PluginSettingsEntry? _selectedPlugin;

    [ObservableProperty]
    private PluginSettingsEntry? _activePluginApp;

    [ObservableProperty]
    private string? _activePluginAppId;

    [ObservableProperty]
    private string? _activePluginNavItemId;

    [ObservableProperty]
    private bool _pluginSettingsOpen;

    [ObservableProperty]
    private PluginFilterOption _pluginFilter = PluginFilterOption.All;

    [ObservableProperty]
    private string _pluginSearch = string.Empty;

    [ObservableProperty]
    private string _pluginActiveFilter = string.Empty;

    [ObservableProperty]
    private bool _pluginInstallDialogOpen;

    [ObservableProperty]
    private string _pluginInstallSource = "github";

    [ObservableProperty]
    private string _pluginInstallInput = string.Empty;

    [ObservableProperty]
    private string _pluginInstallError = string.Empty;

    [ObservableProperty]
    private bool _pluginInstallBusy;

    [ObservableProperty]
    private bool _pluginPermissionDialogOpen;

    [ObservableProperty]
    private PluginSettingsEntry? _pendingPermissionPlugin;

    [ObservableProperty]
    private bool _pluginConfigHasChanges;

    [ObservableProperty]
    private bool _pluginConfigHasErrors;

    [ObservableProperty]
    private bool _pluginConfigSaving;

    [ObservableProperty]
    private string _pluginConfigStatus = string.Empty;

    [ObservableProperty]
    private bool _pluginConfigStatusIsError;

    [ObservableProperty]
    private bool _aiSaving;

    [ObservableProperty]
    private bool _aiUsageExpanded;

    [ObservableProperty]
    private AiUsageStats? _aiUsageStats;

    [ObservableProperty]
    private string _aiUsageCostDisplay = "$0.0000";

    [ObservableProperty]
    private bool _aiUsageHasHistory;

    [ObservableProperty]
    private bool _aiEncryptionWarningVisible;

    [ObservableProperty]
    private bool _aiEncryptionInfoVisible;

    [ObservableProperty]
    private string _aiEncryptionSummary = string.Empty;

    [ObservableProperty]
    private string _aiEncryptionDetail = string.Empty;

    [ObservableProperty]
    private bool _aiHasConfiguredProviders;

    [ObservableProperty]
    private string _statusMessage = "Select a repository to begin.";

    [ObservableProperty]
    private string _bannerMessage = string.Empty;

    [ObservableProperty]
    private ToastKind _bannerKind = ToastKind.Info;

    [ObservableProperty]
    private bool _isBannerVisible;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isRefreshingWorkingStatus;

    [ObservableProperty]
    private BranchInfo? _selectedBranch;

    [ObservableProperty]
    private WorktreeInfo? _selectedWorktree;

    [ObservableProperty]
    private string _worktreeErrorMessage = string.Empty;

    [ObservableProperty]
    private bool _isWorktreeErrorVisible;

    [ObservableProperty]
    private BranchFilterOption _branchFilter = BranchFilterOption.All;

    [ObservableProperty]
    private BranchSortOption _branchSort = BranchSortOption.Name;

    [ObservableProperty]
    private bool _branchFiltersOpen;

    [ObservableProperty]
    private string _branchSearch = string.Empty;

    [ObservableProperty]
    private string _branchActiveFilter = string.Empty;

    [ObservableProperty]
    private bool _pullRequestFiltersOpen;

    [ObservableProperty]
    private PullRequestFilterOption _pullRequestFilter = PullRequestFilterOption.OpenNotDraft;

    [ObservableProperty]
    private PullRequestSortOption _pullRequestSort = PullRequestSortOption.Updated;

    [ObservableProperty]
    private bool _sidebarPullRequestsExpanded = true;

    [ObservableProperty]
    private bool _sidebarPullRequestsFilterOpen;

    [ObservableProperty]
    private string _pullRequestSearch = string.Empty;

    [ObservableProperty]
    private string _pullRequestActiveFilter = string.Empty;

    [ObservableProperty]
    private bool _worktreeFiltersOpen;

    [ObservableProperty]
    private bool _sidebarWorktreesExpanded = true;

    [ObservableProperty]
    private bool _sidebarWorktreesFilterOpen;

    [ObservableProperty]
    private string _worktreeSearch = string.Empty;

    [ObservableProperty]
    private string _worktreeParentFilter = "All";

    [ObservableProperty]
    private WorktreeSortOption _worktreeSort = WorktreeSortOption.LastModified;

    [ObservableProperty]
    private string _worktreeActiveFilter = string.Empty;

    [ObservableProperty]
    private bool _stashFiltersOpen;

    [ObservableProperty]
    private bool _sidebarStashesExpanded;

    [ObservableProperty]
    private bool _sidebarStashesFilterOpen;

    [ObservableProperty]
    private string _stashSearch = string.Empty;

    [ObservableProperty]
    private StashFilterOption _stashFilter = StashFilterOption.All;

    [ObservableProperty]
    private StashSortOption _stashSort = StashSortOption.Date;

    [ObservableProperty]
    private string _stashActiveFilter = string.Empty;

    [ObservableProperty]
    private string _stashErrorMessage = string.Empty;

    [ObservableProperty]
    private bool _isStashErrorVisible;

    [ObservableProperty]
    private bool _commitFiltersOpen;

    [ObservableProperty]
    private bool _sidebarBranchesExpanded = true;

    [ObservableProperty]
    private bool _sidebarBranchesFilterOpen;

    [ObservableProperty]
    private bool _sidebarRemotesExpanded;

    [ObservableProperty]
    private bool _sidebarRemotesFilterOpen;

    [ObservableProperty]
    private string _commitSearch = string.Empty;

    public bool SidebarAnyExpanded =>
        SidebarPullRequestsExpanded ||
        SidebarBranchesExpanded ||
        SidebarRemotesExpanded ||
        SidebarWorktreesExpanded ||
        SidebarStashesExpanded ||
        SidebarReposExpanded;

    public bool SidebarAllExpanded =>
        SidebarPullRequestsExpanded &&
        SidebarBranchesExpanded &&
        SidebarRemotesExpanded &&
        SidebarWorktreesExpanded &&
        SidebarStashesExpanded &&
        SidebarReposExpanded;

    public bool IsPluginAppActive => ActivePluginApp is not null;
    public bool ShowMainCanvas => ActivePluginApp is null;
    public bool ShowEmptyState => ActivePluginApp is null && RepoPath is null;

    public string SidebarExpandAllText => SidebarAllExpanded ? "Collapse all" : "Expand all";

    public bool HasMultipleOpenRepos => OpenRepos.Count > 1;

    public bool IsSettingsActive =>
        string.Equals(ActiveCanvasId, "focus", StringComparison.OrdinalIgnoreCase) &&
        FocusEditorTabIndex == SettingsTabIndex;

    public bool IsSwitchingRepo => !string.IsNullOrWhiteSpace(SwitchingRepoPath);

    public bool IsRefreshSpinning => IsLoading || IsSwitchingRepo;

    public bool CanRefresh => !IsLoading && !IsSwitchingRepo;

    public string RefreshButtonLabel =>
        IsLoading ? "Loading" : IsSwitchingRepo ? "Switching" : "Refresh";

    [ObservableProperty]
    private CommitFilterOption _commitFilter = CommitFilterOption.All;

    [ObservableProperty]
    private CommitSortOption _commitSort = CommitSortOption.Date;

    [ObservableProperty]
    private string _commitActiveFilter = string.Empty;

    [ObservableProperty]
    private string _currentBranchName = string.Empty;

    [ObservableProperty]
    private WorkingStatus? _workingStatus;

    [ObservableProperty]
    private bool _hasWorkingChanges;

    [ObservableProperty]
    private CommitInfo? _selectedCommit;

    [ObservableProperty]
    private string _commitErrorMessage = string.Empty;

    [ObservableProperty]
    private bool _isCommitErrorVisible;

    [ObservableProperty]
    private string _selectedCommitDiffText = string.Empty;

    [ObservableProperty]
    private CommitDiff? _selectedCommitDiff;

    public ObservableCollection<string> ExpandedCommitDiffFiles { get; } = new();

    [ObservableProperty]
    private bool _isLoadingCommitDiff;

    private int _commitDiffRequestId;
    private bool _graphSettingsLoaded;
    private bool _suppressGraphSettingsSave;
    private bool _refsWidthAuto = true;
    private bool _metaWidthAuto = true;
    private bool _canvasSettingsLoaded;
    private bool _suppressCanvasSettingsSave;
    private bool _themeSettingsLoaded;
    private bool _suppressThemeSettingsSave;

    private const double DefaultGraphWidth = 80;
    private const double DefaultRefsWidth = 160;
    private const double DefaultMessageWidth = 360;
    private const double DefaultMetaWidth = 220;
    private const string RepoManagerPluginId = "ledger.repo-manager";

    public const int ChangesTabIndex = 0;
    public const int BranchesTabIndex = 1;
    public const int WorktreesTabIndex = 2;
    public const int CommitsTabIndex = 3;
    public const int StashesTabIndex = 4;
    public const int PullRequestsTabIndex = 5;
    public const int AnalyticsTabIndex = 6;
    public const int ErdTabIndex = 7;
    public const int PreviewTabIndex = 8;
    public const int SettingsTabIndex = 9;

    [ObservableProperty]
    private bool _graphShowGraph = true;

    [ObservableProperty]
    private double _graphGraphWidth = DefaultGraphWidth;

    [ObservableProperty]
    private double _graphRefsWidth = DefaultRefsWidth;

    [ObservableProperty]
    private double _graphMessageWidth = DefaultMessageWidth;

    [ObservableProperty]
    private double _graphMetaWidth = DefaultMetaWidth;

    [ObservableProperty]
    private string _selectedVizChart = "Git Graph";

    [ObservableProperty]
    private string _activeCanvasId = "radar";

    [ObservableProperty]
    private CanvasConfig? _activeCanvas;

    [ObservableProperty]
    private int _activeCanvasIndex;

    [ObservableProperty]
    private int _focusEditorTabIndex;

    [ObservableProperty]
    private bool _canNavigateEditorBack;

    [ObservableProperty]
    private bool _canNavigateEditorForward;

    private readonly List<int> _editorHistory = new();
    private int _editorHistoryIndex = -1;
    private bool _suppressEditorHistory;

    public ObservableCollection<string> StatusMessages { get; } = new();
    public ObservableCollection<BranchInfo> Branches { get; } = new();
    public ObservableCollection<BranchInfo> FilteredBranches { get; } = new();
    public ObservableCollection<BranchInfo> LocalBranches { get; } = new();
    public ObservableCollection<BranchInfo> RemoteBranches { get; } = new();
    public ObservableCollection<BranchInfo> FilteredLocalBranches { get; } = new();
    public ObservableCollection<BranchInfo> FilteredRemoteBranches { get; } = new();
    public ObservableCollection<WorktreeInfo> Worktrees { get; } = new();
    public ObservableCollection<WorktreeInfo> FilteredWorktrees { get; } = new();
    public ObservableCollection<CommitInfo> Commits { get; } = new();
    public ObservableCollection<CommitInfo> FilteredCommits { get; } = new();
    public ObservableCollection<StashInfo> Stashes { get; } = new();
    public ObservableCollection<StashInfo> FilteredStashes { get; } = new();

    // Commit pagination for infinite scroll
    private int _commitPageSize = 100;
    private int _loadedCommitCount;
    private bool _hasMoreCommits = true;
    
    [ObservableProperty]
    private bool _isLoadingMoreCommits;
    
    public bool HasMoreCommits => _hasMoreCommits;

    public ObservableCollection<WorkingFile> StagedFiles { get; } = new();
    public ObservableCollection<WorkingFile> UnstagedFiles { get; } = new();

    public ObservableCollection<CanvasConfig> Canvases { get; } = new();
    public ObservableCollection<string> RecentRepos { get; } = new();
    public ObservableCollection<RepoEntry> OpenRepos { get; } = new();
    public ObservableCollection<RepoEntry> SiblingRepos { get; } = new();
    public ObservableCollection<PluginSettingsEntry> Plugins { get; } = new();
    public ObservableCollection<PluginSettingsEntry> FilteredPlugins { get; } = new();
    public ObservableCollection<PluginSettingsEntry> AppPlugins { get; } = new();
    public ObservableCollection<PluginPanelInstance> OpenPluginPanels { get; } = new();
    public ObservableCollection<PluginPermissionEntry> PendingPluginPermissions { get; } = new();
    public ObservableCollection<PluginSettingEntry> SelectedPluginSettings { get; } = new();
    public ObservableCollection<PluginPermissionEntry> SelectedPluginPermissions { get; } = new();
    public ObservableCollection<PluginNavItemEntry> ActivePluginNavigation { get; } = new();
    public ObservableCollection<AiProviderEntry> AiProviders { get; } = new();
    public ObservableCollection<ToastMessage> Toasts { get; } = new();

    public IReadOnlyList<string> CanvasSlotTypes { get; } = new[] { "list", "editor", "viz" };
    public IReadOnlyList<string> PluginInstallSources { get; } = new[] { "github", "url", "npm" };
    public IReadOnlyList<PluginFilterOption> PluginFilterOptions { get; } = Enum.GetValues<PluginFilterOption>();
    public IReadOnlyList<string> ThemeOptions { get; } = new[]
    {
        "System",
        "Light",
        "Dark",
        "Claude Desktop",
        "Claude Desktop Dark",
        "ChatGPT",
        "Conductor",
        "OpenCode",
        "Cursor",
        "Dark+ (Default)",
        "Light+ (Default)",
        "One Dark Pro",
        "Dracula",
        "GitHub Dark",
        "Night Owl",
        "Monokai Pro"
    };

    public ObservableCollection<string> VizChartOptions { get; } = new()
    {
        "Git Graph",
        "Timeline",
        "Contributors",
        "Tech Tree",
        "ERD"
    };

    [ObservableProperty]
    private WorkingFile? _selectedStagedFile;

    [ObservableProperty]
    private WorkingFile? _selectedUnstagedFile;

    [ObservableProperty]
    private string _diffText = string.Empty;

    [ObservableProperty]
    private string _commitSummary = string.Empty;

    [ObservableProperty]
    private string _commitDescription = string.Empty;

    [ObservableProperty]
    private int _behindCount;

    [ObservableProperty]
    private bool _canCommit;

    // Commit form options
    [ObservableProperty]
    private bool _pushAfterCommit = true;

    [ObservableProperty]
    private bool _createNewBranch;

    [ObservableProperty]
    private string _newBranchFolder = "feature";

    [ObservableProperty]
    private string _newBranchName = string.Empty;

    [ObservableProperty]
    private bool _createPullRequest;

    [ObservableProperty]
    private string _prTitle = string.Empty;

    [ObservableProperty]
    private string _prBody = string.Empty;

    [ObservableProperty]
    private bool _prDraft;

    public IReadOnlyList<string> BranchFolderOptions { get; } = new[] { "feature", "bugfix", "hotfix", "release", "custom" };

    // Discard confirmation state
    [ObservableProperty]
    private string? _discardFileConfirmPath;

    [ObservableProperty]
    private bool _discardAllConfirm;

    [ObservableProperty]
    private int? _discardHunkConfirmIndex;

    [ObservableProperty]
    private bool _discardLinesConfirm;

    // Branch actions
    [ObservableProperty]
    private bool _isRenamingBranch;

    [ObservableProperty]
    private string _renameBranchNewName = string.Empty;

    [ObservableProperty]
    private bool _isCreatingPrFromBranch;

    [ObservableProperty]
    private string _branchPrTitle = string.Empty;

    [ObservableProperty]
    private string _branchPrBody = string.Empty;

    [ObservableProperty]
    private bool _branchPrDraft;

    // New branch dialog
    [ObservableProperty]
    private bool _newBranchDialogOpen;

    [ObservableProperty]
    private string _newBranchDialogName = string.Empty;

    // New worktree dialog
    [ObservableProperty]
    private bool _newWorktreeDialogOpen;

    [ObservableProperty]
    private bool _newWorktreeUseExistingBranch;

    [ObservableProperty]
    private string _newWorktreeBranchName = string.Empty;

    [ObservableProperty]
    private string _newWorktreeExistingBranchName = string.Empty;

    [ObservableProperty]
    private string _newWorktreePath = string.Empty;

    // PR review comment
    [ObservableProperty]
    private string _prReviewComment = string.Empty;

    [ObservableProperty]
    private string _repoSearch = string.Empty;

    [ObservableProperty]
    private bool _sidebarReposExpanded = true;

    [ObservableProperty]
    private bool _sidebarReposFilterOpen;

    // Stash creation
    [ObservableProperty]
    private string _newStashMessage = string.Empty;

    [ObservableProperty]
    private bool _stashIncludeUntracked = true;

    // Commit amend
    [ObservableProperty]
    private bool _amendCommit;

    // Reset mode
    [ObservableProperty]
    private string _resetMode = "Mixed";

    public List<string> ResetModes { get; } = new() { "Soft", "Mixed", "Hard" };

    // Pull options
    [ObservableProperty]
    private bool _pullWithRebase = true;

    public ObservableCollection<StashFile> StashFiles { get; } = new();

    [ObservableProperty]
    private StashInfo? _selectedStash;

    [ObservableProperty]
    private StashFile? _selectedStashFile;

    [ObservableProperty]
    private string _stashDiffText = string.Empty;

    [ObservableProperty]
    private bool _isLoadingStashDiff;

    [ObservableProperty]
    private string _stashTargetBranch = string.Empty;

    public ObservableCollection<PullRequestInfo> PullRequests { get; } = new();
    public ObservableCollection<PullRequestInfo> FilteredPullRequests { get; } = new();

    [ObservableProperty]
    private PullRequestInfo? _selectedPullRequest;

    [ObservableProperty]
    private PullRequestDetail? _pullRequestDetail;
    private CommitDiff? _pullRequestDiff;

    [ObservableProperty]
    private string _pullRequestDetailText = string.Empty;

    [ObservableProperty]
    private string _pullRequestErrorMessage = string.Empty;

    [ObservableProperty]
    private bool _isPullRequestErrorVisible;

    [ObservableProperty]
    private string _pullRequestFileSearch = string.Empty;

    [ObservableProperty]
    private string _pullRequestCommitSearch = string.Empty;

    [ObservableProperty]
    private string _pullRequestConversationSearch = string.Empty;

    [ObservableProperty]
    private bool _showAiPullRequestComments = true;

    [ObservableProperty]
    private PullRequestFile? _selectedPullRequestFile;

    [ObservableProperty]
    private CommitDiffFile? _selectedPullRequestFileDiff;

    [ObservableProperty]
    private bool _isLoadingPullRequestFileDiff;

    public ObservableCollection<PullRequestFile> PullRequestFiles { get; } = new();
    public ObservableCollection<PullRequestFile> FilteredPullRequestFiles { get; } = new();
    public ObservableCollection<PullRequestCommit> PullRequestCommits { get; } = new();
    public ObservableCollection<PullRequestCommit> FilteredPullRequestCommits { get; } = new();
    public ObservableCollection<PullRequestTimelineItem> PullRequestTimeline { get; } = new();
    public ObservableCollection<PullRequestTimelineItem> FilteredPullRequestTimeline { get; } = new();
    public ObservableCollection<PullRequestThread> PullRequestThreads { get; } = new();
    public ObservableCollection<PullRequestThread> FilteredPullRequestThreads { get; } = new();
    public ObservableCollection<PullRequestReviewComment> PullRequestReviewComments { get; } = new();
    public ObservableCollection<PullRequestReviewComment> FilteredPullRequestReviewComments { get; } = new();
    public ObservableCollection<PullRequestFileThread> PullRequestFileThreads { get; } = new();
    public ObservableCollection<PullRequestFileThread> FilteredPullRequestFileThreads { get; } = new();
    public ObservableCollection<PullRequestReviewComment> SelectedPullRequestFileComments { get; } = new();

    [ObservableProperty]
    private StagingFileDiff? _selectedFileDiff;

    [ObservableProperty]
    private bool _isLoadingStagingDiff;

    [ObservableProperty]
    private bool _isEditingStagingFile;

    [ObservableProperty]
    private string _stagingEditContent = string.Empty;

    [ObservableProperty]
    private bool _isLoadingStagingEdit;

    [ObservableProperty]
    private bool _isSavingStagingEdit;

    public ObservableCollection<StagingDiffHunkViewModel> StagingDiffHunks { get; } = new();

    private readonly Dictionary<int, HashSet<int>> _selectedStagingLines = new();

    public int SelectedStagingLineCount => _selectedStagingLines.Values.Sum(set => set.Count);
    public bool HasSelectedStagingLines => SelectedStagingLineCount > 0;
    public bool HasStagingDiscardConfirm =>
        DiscardLinesConfirm ||
        DiscardAllConfirm ||
        DiscardHunkConfirmIndex.HasValue ||
        !string.IsNullOrWhiteSpace(DiscardFileConfirmPath);

    public ObservableCollection<RepoEntry> FilteredOpenRepos { get; } = new();
    public ObservableCollection<RepoEntry> FilteredSiblingRepos { get; } = new();

    public ObservableCollection<ContributorStat> Contributors { get; } = new();
    public ObservableCollection<ContributorSummary> ContributorSummaries { get; } = new();
    public ObservableCollection<MergeCommitInfo> MergeCommits { get; } = new();

    public ObservableCollection<AuthorIdentity> MailmapIdentities { get; } = new();
    public ObservableCollection<MailmapEntry> MailmapEntries { get; } = new();
    public ObservableCollection<MailmapSuggestion> MailmapSuggestions { get; } = new();

    [ObservableProperty]
    private AuthorIdentity? _selectedMailmapCanonical;

    [ObservableProperty]
    private AuthorIdentity? _selectedMailmapAlias;

    [ObservableProperty]
    private string _mailmapStatus = string.Empty;

    public int MailmapIdentityCount => MailmapIdentities.Count;
    public int MailmapEntryCount => MailmapEntries.Count;
    public int MailmapSuggestionCount => MailmapSuggestions.Count;

    [ObservableProperty]
    private string _branchCommitSearch = string.Empty;

    [ObservableProperty]
    private string _branchDiffMode = "Two-dot (A..B)";

    [ObservableProperty]
    private string _branchDiffText = string.Empty;

    [ObservableProperty]
    private CommitDiff? _branchDiff;

    [ObservableProperty]
    private bool _hasBranchDiff;

    [ObservableProperty]
    private int _branchDiffConflictCount;

    [ObservableProperty]
    private string _branchErrorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBranchErrorVisible;

    [ObservableProperty]
    private bool _isLoadingBranchDiff;

    public ObservableCollection<CommitInfo> BranchCommits { get; } = new();
    public ObservableCollection<CommitInfo> FilteredBranchCommits { get; } = new();

    [ObservableProperty]
    private string _erdSummary = "No ERD loaded.";

    [ObservableProperty]
    private ErdSchema? _erdSchema;

    public ObservableCollection<PreviewProviderInfo> PreviewProviders { get; } = new();

    [ObservableProperty]
    private PreviewProviderInfo? _selectedPreviewProvider;

    [ObservableProperty]
    private string _previewStatus = "";

    [ObservableProperty]
    private string _previewUrl = "";

    public bool HasPreviewProvider => PreviewProviders.Any(p => p.IsAvailable);

    public PreviewProviderInfo? BestPreviewProvider =>
        PreviewProviders.FirstOrDefault(p => p.IsAvailable) ?? PreviewProviders.FirstOrDefault();

    public string PreviewProviderHint => BuildPreviewProviderHint();

    public IReadOnlyList<BranchFilterOption> BranchFilterOptions { get; } = Enum.GetValues<BranchFilterOption>();
    public IReadOnlyList<BranchSortOption> BranchSortOptions { get; } = Enum.GetValues<BranchSortOption>();
    public IReadOnlyList<PullRequestFilterOption> PullRequestFilterOptions { get; } = Enum.GetValues<PullRequestFilterOption>();
    public IReadOnlyList<PullRequestSortOption> PullRequestSortOptions { get; } = Enum.GetValues<PullRequestSortOption>();
    public IReadOnlyList<WorktreeSortOption> WorktreeSortOptions { get; } = Enum.GetValues<WorktreeSortOption>();
    public IReadOnlyList<StashFilterOption> StashFilterOptions { get; } = Enum.GetValues<StashFilterOption>();
    public IReadOnlyList<StashSortOption> StashSortOptions { get; } = Enum.GetValues<StashSortOption>();
    public IReadOnlyList<CommitFilterOption> CommitFilterOptions { get; } = Enum.GetValues<CommitFilterOption>();
    public IReadOnlyList<CommitSortOption> CommitSortOptions { get; } = Enum.GetValues<CommitSortOption>();
    public ObservableCollection<string> WorktreeParentFilterOptions { get; } = new();
    public IReadOnlyList<string> BranchDiffModes { get; } = new[]
    {
        "Two-dot (A..B)",
        "Three-dot (A...B)",
        "PR Preview"
    };

    public MainWindowViewModel(
        ISettingsStore settingsStore,
        IRepoSelectionService repoSelectionService,
        GitReadService gitReadService,
        GitWriteService gitWriteService,
        GhService ghService,
        AnalyticsService analyticsService,
        MailmapService mailmapService,
        ErdParserService erdParserService,
        PreviewService previewService,
        AiService aiService,
        ThemeService themeService,
        PluginHost pluginHost,
        PluginRegistryService pluginRegistryService,
        ILogger<MainWindowViewModel> logger)
    {
        _settingsStore = settingsStore;
        _repoSelectionService = repoSelectionService;
        _gitReadService = gitReadService;
        _gitWriteService = gitWriteService;
        _ghService = ghService;
        _analyticsService = analyticsService;
        _mailmapService = mailmapService;
        _erdParserService = erdParserService;
        _previewService = previewService;
        _aiService = aiService;
        _themeService = themeService;
        _pluginHost = pluginHost;
        _pluginRegistryService = pluginRegistryService;
        _logger = logger;
        InitializeEditorHistory();
        OpenRepos.CollectionChanged += (_, __) =>
        {
            ApplyRepoFilters();
            OnPropertyChanged(nameof(HasMultipleOpenRepos));
        };
        SiblingRepos.CollectionChanged += (_, __) => ApplyRepoFilters();
        PreviewProviders.CollectionChanged += (_, __) => NotifyPreviewProviderChanged();
        MailmapIdentities.CollectionChanged += (_, __) => OnPropertyChanged(nameof(MailmapIdentityCount));
        MailmapEntries.CollectionChanged += (_, __) => OnPropertyChanged(nameof(MailmapEntryCount));
        MailmapSuggestions.CollectionChanged += (_, __) => OnPropertyChanged(nameof(MailmapSuggestionCount));
        Plugins.CollectionChanged += (_, __) =>
        {
            ApplyPluginFilters();
            UpdateActivePluginApp();
            PluginEmptyMessage = Plugins.Count == 0 ? "No plugins installed." : string.Empty;
        };
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await LoadThemeSettingsAsync(cancellationToken);
        await LoadAiSettingsAsync(cancellationToken);
        await LoadPluginSettingsAsync(cancellationToken);
        await LoadCanvasSettingsAsync(cancellationToken);
        await LoadRecentReposAsync(cancellationToken);
        await LoadRepoManagerAsync(cancellationToken);
        var lastRepo = await _repoSelectionService.GetLastRepoPathAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(lastRepo))
        {
            RepoPath = lastRepo;
            StatusMessage = "Loaded last repository.";
            AddStatus("Loaded last repository.");
            await LoadGraphColumnSettingsAsync(cancellationToken);
            await RefreshAsync(cancellationToken);
        }
    }

    public async Task SelectRepoAsync(IStorageProvider storageProvider, CancellationToken cancellationToken = default)
    {
        if (storageProvider is null)
        {
            StatusMessage = "Storage provider unavailable.";
            return;
        }

        var results = await storageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Select Repository"
        });

        var folder = results?.FirstOrDefault();
        if (folder is null)
        {
            StatusMessage = "Repository selection cancelled.";
            return;
        }

        RepoPath = folder.Path.LocalPath;
        await _repoSelectionService.SetLastRepoPathAsync(RepoPath, cancellationToken);
        await AddRecentRepoAsync(RepoPath, cancellationToken);
        await AddOpenRepoAsync(RepoPath, cancellationToken);
        StatusMessage = "Repository selected.";
        AddStatus($"Repository selected: {RepoPath}");
        _logger.LogInformation("Repository selected: {RepoPath}", RepoPath);
        await LoadGraphColumnSettingsAsync(cancellationToken);
        await LoadRepoManagerAsync(cancellationToken);
        await RefreshAsync(cancellationToken);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            StatusMessage = "No repository selected.";
            ShowBanner("No repository selected.", ToastKind.Warning);
            return;
        }

        IsLoading = true;
        try
        {
            var isValid = await _gitReadService.ValidateRepoAsync(RepoPath, cancellationToken);
            if (!isValid)
            {
                StatusMessage = "Selected path is not a git repository.";
                AddStatus("Invalid git repository.");
                ShowBanner("Selected path is not a git repository.", ToastKind.Error);
                return;
            }

            // Load graph settings first (needed for UI layout)
            await LoadGraphColumnSettingsAsync(cancellationToken);
            
            var repoPath = RepoPath!;

            // Phase 1: Load essential data sequentially to ensure UI thread safety
            await LoadBranchesAsync(includeMetadata: false, cancellationToken);
            await LoadWorkingStatusAsync(cancellationToken);

            // Phase 1.5: Load branch metadata + behind count in background to keep UI responsive
            _ = Task.Run(async () =>
            {
                try
                {
                    var branchesTask = _gitReadService.GetBranchesWithMetadataAsync(repoPath, cancellationToken);
                    var behindTask = _gitReadService.GetBehindCountAsync(repoPath, cancellationToken);
                    await Task.WhenAll(branchesTask, behindTask);

                    Dispatcher.UIThread.Post(() =>
                    {
                        if (!string.Equals(RepoPath, repoPath, StringComparison.OrdinalIgnoreCase))
                        {
                            return;
                        }

                        ApplyBranches(branchesTask.Result);
                        BehindCount = behindTask.Result;
                    });
                }
                catch (OperationCanceledException)
                {
                    // Ignore cancellation.
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load branch metadata.");
                }
            }, cancellationToken);

            // Phase 2: Load secondary data sequentially 
            await LoadWorktreesAsync(cancellationToken);
            await LoadCommitsAsync(cancellationToken);
            await LoadStashesAsync(cancellationToken);

            // Phase 3: Load external/slow data in background (fire and forget)
            _ = Task.Run(async () =>
            {
                try
                {
                    // Load data in background first
                    var prsTask = _ghService.GetPullRequestsAsync(RepoPath!, cancellationToken);
                    var contributorsTask = _analyticsService.GetContributorStatsAsync(RepoPath!, cancellationToken);
                    var mergesTask = _analyticsService.GetTechTreeAsync(RepoPath!, 25, cancellationToken);
                    var mailmapIdentitiesTask = _mailmapService.GetAuthorIdentitiesAsync(RepoPath!, cancellationToken);
                    var mailmapEntriesTask = _mailmapService.GetMailmapAsync(RepoPath!, cancellationToken);
                    var erdTask = _erdParserService.ParseAsync(RepoPath!, cancellationToken);
                    var providersTask = _previewService.GetProvidersAsync(RepoPath!, cancellationToken);
                    
                    await Task.WhenAll(prsTask, contributorsTask, mergesTask, mailmapIdentitiesTask, mailmapEntriesTask, erdTask, providersTask);
                    
                    // Marshal UI updates to UI thread
                    Dispatcher.UIThread.Post(() =>
                    {
                        try
                        {
                            // Update PRs
                            PullRequests.Clear();
                            foreach (var pr in prsTask.Result)
                            {
                                PullRequests.Add(pr);
                            }
                            ApplyPullRequestFilters();
                            
                            // Update analytics
                            Contributors.Clear();
                            foreach (var c in contributorsTask.Result)
                            {
                                Contributors.Add(c);
                            }
                            ContributorSummaries.Clear();
                            foreach (var group in contributorsTask.Result
                                .GroupBy(contributor => new { contributor.Name, contributor.Email })
                                .OrderByDescending(group => group.Count()))
                            {
                                var lastDate = group.Max(item => item.Date);
                                ContributorSummaries.Add(new ContributorSummary(
                                    group.Key.Name,
                                    group.Key.Email,
                                    group.Count(),
                                    lastDate));
                            }
                            MergeCommits.Clear();
                            foreach (var m in mergesTask.Result)
                            {
                                MergeCommits.Add(m);
                            }

                            // Update mailmap
                            MailmapIdentities.Clear();
                            foreach (var identity in mailmapIdentitiesTask.Result)
                            {
                                MailmapIdentities.Add(identity);
                            }
                            MailmapEntries.Clear();
                            foreach (var entry in mailmapEntriesTask.Result)
                            {
                                MailmapEntries.Add(entry);
                            }
                            MailmapSuggestions.Clear();
                            foreach (var suggestion in _mailmapService.BuildSuggestions(mailmapIdentitiesTask.Result))
                            {
                                MailmapSuggestions.Add(suggestion);
                            }
                            SelectedMailmapCanonical ??= MailmapIdentities.FirstOrDefault();
                            SelectedMailmapAlias ??= MailmapIdentities.FirstOrDefault();
                            MailmapStatus = $"Loaded {MailmapEntryCount} mappings.";
                            
                            // Update ERD
                            var schema = erdTask.Result;
                            ErdSummary = schema is null 
                                ? "No Mermaid ERD file found."
                                : $"Framework: {schema.Framework}\nSource: {schema.Source}\nEntities: {schema.Entities.Count}\nRelationships: {schema.Relationships.Count}";
                            ErdSchema = schema;
                            
                            // Update preview providers
                            PreviewProviders.Clear();
                            foreach (var p in providersTask.Result)
                            {
                                PreviewProviders.Add(p);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to update UI with deferred data.");
                        }
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load deferred data.");
                }
            }, cancellationToken);

            StatusMessage = "Repository data refreshed.";
            AddStatus("Repository data refreshed.");
            AddToast("Repository data refreshed.", ToastKind.Success);
            ClearBanner();
        }
        catch (Exception ex)
        {
            StatusMessage = "Failed to refresh repository data.";
            AddStatus("Refresh failed.");
            ShowBanner("Failed to refresh repository data.", ToastKind.Error);
            AddToast("Refresh failed.", ToastKind.Error);
            _logger.LogError(ex, "Failed to refresh repository data.");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadBranchesAsync(bool includeMetadata, CancellationToken cancellationToken)
    {
        var branches = await FetchBranchesAsync(includeMetadata, cancellationToken);
        ApplyBranches(branches);
    }

    private async Task<IReadOnlyList<BranchInfo>> FetchBranchesAsync(bool includeMetadata, CancellationToken cancellationToken)
    {
        return includeMetadata
            ? await _gitReadService.GetBranchesWithMetadataAsync(RepoPath!, cancellationToken)
            : await _gitReadService.GetBranchesBasicAsync(RepoPath!, cancellationToken);
    }

    private void ApplyBranches(IReadOnlyList<BranchInfo> branches)
    {
        Branches.Clear();
        LocalBranches.Clear();
        RemoteBranches.Clear();
        foreach (var branch in branches)
        {
            Branches.Add(branch);
            if (branch.IsRemote)
            {
                RemoteBranches.Add(branch);
            }
            else
            {
                LocalBranches.Add(branch);
            }
        }

        CurrentBranchName = Branches.FirstOrDefault(b => b.IsCurrent && !b.IsRemote)?.Name
            ?? Branches.FirstOrDefault(b => b.IsCurrent)?.Name
            ?? string.Empty;
        ApplyBranchFilterSort();
    }

    private async Task LoadWorktreesAsync(CancellationToken cancellationToken)
    {
        try
        {
            Worktrees.Clear();
            var worktrees = await _gitReadService.GetWorktreesAsync(RepoPath!, cancellationToken);
            foreach (var worktree in worktrees)
            {
                Worktrees.Add(worktree);
            }

            WorktreeErrorMessage = string.Empty;
            IsWorktreeErrorVisible = false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load worktrees.");
            WorktreeErrorMessage = "Failed to load worktrees.";
            IsWorktreeErrorVisible = true;
        }

        RefreshWorktreeParentFilters();
        ApplyWorktreeFilters();
    }

    private async Task LoadCommitsAsync(CancellationToken cancellationToken)
    {
        try
        {
            Commits.Clear();
            _loadedCommitCount = 0;
            _hasMoreCommits = true;
            
            var commits = await _gitReadService.GetCommitsAsync(RepoPath!, _commitPageSize, cancellationToken);
            foreach (var commit in commits)
            {
                Commits.Add(commit);
            }
            
            _loadedCommitCount = commits.Count;
            _hasMoreCommits = commits.Count >= _commitPageSize;

            CommitErrorMessage = string.Empty;
            IsCommitErrorVisible = false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load commits.");
            CommitErrorMessage = "Failed to load commits.";
            IsCommitErrorVisible = true;
        }

        ApplyCommitFilters();
        UpdateBranchDetail();
        UpdateAutoGraphColumnWidths();
        OnPropertyChanged(nameof(HasMoreCommits));
    }

    public async Task LoadMoreCommitsAsync(CancellationToken cancellationToken = default)
    {
        if (!_hasMoreCommits || IsLoadingMoreCommits || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        IsLoadingMoreCommits = true;
        try
        {
            var commits = await _gitReadService.GetCommitsAsync(
                RepoPath!, 
                _commitPageSize, 
                cancellationToken, 
                skip: _loadedCommitCount);
            
            foreach (var commit in commits)
            {
                Commits.Add(commit);
            }
            
            _loadedCommitCount += commits.Count;
            _hasMoreCommits = commits.Count >= _commitPageSize;
            
            ApplyCommitFilters();
            OnPropertyChanged(nameof(HasMoreCommits));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load more commits.");
        }
        finally
        {
            IsLoadingMoreCommits = false;
        }
    }

    private async Task LoadStashesAsync(CancellationToken cancellationToken)
    {
        try
        {
            Stashes.Clear();
            var stashes = await _gitReadService.GetStashesAsync(RepoPath!, cancellationToken);
            foreach (var stash in stashes)
            {
                Stashes.Add(stash);
            }

            StashErrorMessage = string.Empty;
            IsStashErrorVisible = false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load stashes.");
            StashErrorMessage = "Failed to load stashes.";
            IsStashErrorVisible = true;
        }

        ApplyStashFilters();
    }

    private async Task LoadPullRequestsAsync(CancellationToken cancellationToken)
    {
        PullRequests.Clear();
        var prs = await _ghService.GetPullRequestsAsync(RepoPath!, cancellationToken);
        foreach (var pr in prs)
        {
            PullRequests.Add(pr);
        }

        ApplyPullRequestFilters();
    }

    private async Task LoadAnalyticsAsync(CancellationToken cancellationToken)
    {
        Contributors.Clear();
        ContributorSummaries.Clear();
        MergeCommits.Clear();

        var contributors = await _analyticsService.GetContributorStatsAsync(RepoPath!, cancellationToken);
        foreach (var contributor in contributors)
        {
            Contributors.Add(contributor);
        }

        foreach (var group in contributors
            .GroupBy(contributor => new { contributor.Name, contributor.Email })
            .OrderByDescending(group => group.Count()))
        {
            var lastDate = group.Max(item => item.Date);
            ContributorSummaries.Add(new ContributorSummary(
                group.Key.Name,
                group.Key.Email,
                group.Count(),
                lastDate));
        }

        var merges = await _analyticsService.GetTechTreeAsync(RepoPath!, 25, cancellationToken);
        foreach (var merge in merges)
        {
            MergeCommits.Add(merge);
        }
    }

    private async Task LoadMailmapAsync(CancellationToken cancellationToken)
    {
        MailmapIdentities.Clear();
        MailmapEntries.Clear();
        MailmapSuggestions.Clear();

        var identities = await _mailmapService.GetAuthorIdentitiesAsync(RepoPath!, cancellationToken);
        foreach (var identity in identities)
        {
            MailmapIdentities.Add(identity);
        }

        var entries = await _mailmapService.GetMailmapAsync(RepoPath!, cancellationToken);
        foreach (var entry in entries)
        {
            MailmapEntries.Add(entry);
        }

        var suggestions = _mailmapService.BuildSuggestions(identities);
        foreach (var suggestion in suggestions)
        {
            MailmapSuggestions.Add(suggestion);
        }

        SelectedMailmapCanonical ??= MailmapIdentities.FirstOrDefault();
        SelectedMailmapAlias ??= MailmapIdentities.FirstOrDefault();
        MailmapStatus = $"Loaded {MailmapEntryCount} mappings.";
    }

    private async Task LoadErdAsync(CancellationToken cancellationToken)
    {
        var schema = await _erdParserService.ParseAsync(RepoPath!, cancellationToken);
        if (schema is null)
        {
            ErdSummary = "No Mermaid ERD file found.";
            ErdSchema = null;
            return;
        }

        ErdSummary = $"Framework: {schema.Framework}\nSource: {schema.Source}\nEntities: {schema.Entities.Count}\nRelationships: {schema.Relationships.Count}";
        ErdSchema = schema;
    }

    private async Task LoadPreviewProvidersAsync(CancellationToken cancellationToken)
    {
        PreviewProviders.Clear();
        var providers = await _previewService.GetProvidersAsync(RepoPath!, cancellationToken);
        foreach (var provider in providers)
        {
            PreviewProviders.Add(provider);
        }
    }

    private void NotifyPreviewProviderChanged()
    {
        OnPropertyChanged(nameof(HasPreviewProvider));
        OnPropertyChanged(nameof(BestPreviewProvider));
        OnPropertyChanged(nameof(PreviewProviderHint));
    }

    private string BuildPreviewProviderHint()
    {
        if (PreviewProviders.Count == 0)
        {
            return "No preview providers available.";
        }

        var available = PreviewProviders.FirstOrDefault(p => p.IsAvailable);
        if (available is not null)
        {
            return $"Open preview with {available.Name}.";
        }

        var fallback = PreviewProviders.FirstOrDefault();
        return string.IsNullOrWhiteSpace(fallback?.Reason)
            ? "Preview provider unavailable."
            : fallback.Reason;
    }

    private async Task LoadWorkingStatusAsync(CancellationToken cancellationToken)
    {
        IsRefreshingWorkingStatus = true;
        StagedFiles.Clear();
        UnstagedFiles.Clear();

        var status = await _gitReadService.GetWorkingStatusAsync(RepoPath!, cancellationToken);
        foreach (var file in status.Staged)
        {
            StagedFiles.Add(file);
        }

        foreach (var file in status.Unstaged)
        {
            UnstagedFiles.Add(file);
        }

        WorkingStatus = status;
        HasWorkingChanges = status.Staged.Count > 0 || status.Unstaged.Count > 0;

        IsRefreshingWorkingStatus = false;
        UpdateCanCommit();
        UpdateStagingStats();
    }

    private async Task RefreshBehindCountAsync(CancellationToken cancellationToken)
    {
        BehindCount = await _gitReadService.GetBehindCountAsync(RepoPath!, cancellationToken);
    }

    public void AddStatus(string message)
    {
        StatusMessages.Insert(0, message);
        while (StatusMessages.Count > 5)
        {
            StatusMessages.RemoveAt(StatusMessages.Count - 1);
        }
    }

    public bool IsBehind => BehindCount > 0;

    // Computed properties for staging panel
    public int TotalAdditions => StagedFiles.Sum(f => f.Additions) + UnstagedFiles.Sum(f => f.Additions);
    public int TotalDeletions => StagedFiles.Sum(f => f.Deletions) + UnstagedFiles.Sum(f => f.Deletions);
    public int DiffAdditions => SelectedFileDiff?.Additions ?? SelectedFile?.Additions ?? 0;
    public int DiffDeletions => SelectedFileDiff?.Deletions ?? SelectedFile?.Deletions ?? 0;

    public WorkingFile? SelectedFile => SelectedStagedFile ?? SelectedUnstagedFile;
    public bool CanEditSelectedFile => SelectedFile is { IsStaged: false } file && !IsDeletedStatus(file.Status);

    public string TargetBranch => !string.IsNullOrWhiteSpace(NewBranchFullName) ? NewBranchFullName : (CurrentBranchName ?? "remote");

    public string NewBranchFullName => CreateNewBranch && !string.IsNullOrWhiteSpace(NewBranchName)
        ? $"{NewBranchFolder}/{NewBranchName}"
        : string.Empty;

    public bool ShowCreatePROption => PushAfterCommit && !string.IsNullOrEmpty(TargetBranch) &&
        !TargetBranch.Equals("main", StringComparison.OrdinalIgnoreCase) &&
        !TargetBranch.Equals("master", StringComparison.OrdinalIgnoreCase);

    [ObservableProperty]
    private bool _showBehindPrompt;

    public string CommitButtonText
    {
        get
        {
            var fileCount = StagedFiles.Count;
            var filesText = fileCount == 1 ? "file" : "files";

            if (!string.IsNullOrWhiteSpace(NewBranchFullName))
            {
                if (PushAfterCommit)
                {
                    return CreatePullRequest ? "Branch → Commit → Push → PR" : "Create Branch & Commit & Push";
                }
                return "Create Branch & Commit";
            }

            if (PushAfterCommit)
            {
                return CreatePullRequest ? "Commit → Push → Create PR" : $"Commit & Push {fileCount} {filesText}";
            }

            return $"Commit {fileCount} {filesText}";
        }
    }

    public async Task CheckoutSelectedBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedBranch is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var branchName = SelectedBranch.Name;
        if (SelectedBranch.IsRemote)
        {
            var result = await _gitWriteService.CheckoutRemoteBranchAsync(RepoPath, branchName, cancellationToken);
            await HandleOperationAsync(result, cancellationToken);
        }
        else
        {
            var result = await _gitWriteService.CheckoutBranchAsync(RepoPath, branchName, cancellationToken);
            await HandleOperationAsync(result, cancellationToken);
        }
    }

    public async Task CheckoutSelectedRemoteBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedBranch is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        if (!SelectedBranch.IsRemote)
        {
            AddStatus("Selected branch is not remote.");
            return;
        }

        var result = await _gitWriteService.CheckoutRemoteBranchAsync(RepoPath, SelectedBranch.Name, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task CheckoutSelectedWorktreeAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedWorktree is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.CheckoutWorktreeBranchAsync(RepoPath, SelectedWorktree, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task ApplySelectedWorktreeAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedWorktree is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.ApplyWorktreeChangesAsync(RepoPath, SelectedWorktree, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task RescueSelectedWorktreeAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedWorktree is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.RescueWorktreeAsync(RepoPath, SelectedWorktree, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    // Branch Actions
    public async Task DeleteSelectedBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedBranch is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        if (SelectedBranch.IsCurrent)
        {
            ShowBanner("Cannot delete the currently checked out branch", ToastKind.Error);
            return;
        }

        var result = await _gitWriteService.DeleteBranchAsync(RepoPath, SelectedBranch.Name, SelectedBranch.IsRemote, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task RenameBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedBranch is null || string.IsNullOrWhiteSpace(RepoPath) || string.IsNullOrWhiteSpace(RenameBranchNewName))
        {
            return;
        }

        if (SelectedBranch.IsRemote)
        {
            ShowBanner("Cannot rename a remote branch", ToastKind.Error);
            return;
        }

        var result = await _gitWriteService.RenameBranchAsync(RepoPath, SelectedBranch.Name, RenameBranchNewName, cancellationToken);
        if (result.Success)
        {
            IsRenamingBranch = false;
            RenameBranchNewName = string.Empty;
        }
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task PushSelectedBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedBranch is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.PushBranchAsync(RepoPath, SelectedBranch.Name, true, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task CreatePullRequestFromBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedBranch is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        if (SelectedBranch.IsRemote)
        {
            ShowBanner("Cannot create PR from a remote branch", ToastKind.Error);
            return;
        }

        var title = !string.IsNullOrWhiteSpace(BranchPrTitle) ? BranchPrTitle : $"PR: {SelectedBranch.Name}";
        var result = await _ghService.CreatePullRequestAsync(RepoPath, title, BranchPrBody, SelectedBranch.Name, BranchPrDraft, cancellationToken);
        if (result.Success)
        {
            IsCreatingPrFromBranch = false;
            BranchPrTitle = string.Empty;
            BranchPrBody = string.Empty;
            BranchPrDraft = false;
            await LoadPullRequestsAsync(cancellationToken);
        }
        await HandleOperationAsync(result, cancellationToken);
    }

    public void StartRenamingBranch()
    {
        if (SelectedBranch is null) return;
        RenameBranchNewName = SelectedBranch.Name;
        IsRenamingBranch = true;
    }

    public void CancelRenamingBranch()
    {
        IsRenamingBranch = false;
        RenameBranchNewName = string.Empty;
    }

    public void StartCreatingPrFromBranch()
    {
        if (SelectedBranch is null) return;
        BranchPrTitle = $"PR: {SelectedBranch.Name}";
        IsCreatingPrFromBranch = true;
    }

    public void CancelCreatingPrFromBranch()
    {
        IsCreatingPrFromBranch = false;
        BranchPrTitle = string.Empty;
        BranchPrBody = string.Empty;
        BranchPrDraft = false;
    }

    // New Branch Dialog
    public void OpenNewBranchDialog()
    {
        NewBranchDialogName = string.Empty;
        NewBranchDialogOpen = true;
    }

    public void CloseNewBranchDialog()
    {
        NewBranchDialogOpen = false;
        NewBranchDialogName = string.Empty;
    }

    public async Task CreateNewBranchFromDialogAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath) || string.IsNullOrWhiteSpace(NewBranchDialogName))
        {
            return;
        }

        var result = await _gitWriteService.CreateBranchAsync(RepoPath, NewBranchDialogName, true, cancellationToken);
        if (result.Success)
        {
            CloseNewBranchDialog();
        }
        await HandleOperationAsync(result, cancellationToken);
    }

    // Worktree Actions
    public void OpenSelectedWorktreeInFileManager()
    {
        if (SelectedWorktree is null)
        {
            return;
        }

        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = SelectedWorktree.Path,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            ShowBanner($"Failed to open in file manager: {ex.Message}", ToastKind.Error);
        }
    }

    public async Task DeleteSelectedWorktreeAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedWorktree is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.DeleteWorktreeAsync(RepoPath, SelectedWorktree, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task CreateWorktreeAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var branchName = NewWorktreeUseExistingBranch ? NewWorktreeExistingBranchName : NewWorktreeBranchName;
        if (string.IsNullOrWhiteSpace(branchName))
        {
            ShowBanner("Branch name is required to create a worktree.", ToastKind.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(NewWorktreePath))
        {
            ShowBanner("Worktree path is required.", ToastKind.Warning);
            return;
        }

        var result = await _gitWriteService.CreateWorktreeAsync(
            RepoPath,
            NewWorktreePath,
            branchName,
            createBranch: !NewWorktreeUseExistingBranch,
            cancellationToken);

        if (result.Success)
        {
            CloseNewWorktreeDialog();
        }

        await HandleOperationAsync(result, cancellationToken);
    }

    public void OpenNewWorktreeDialog()
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        NewWorktreeUseExistingBranch = false;
        NewWorktreeBranchName = string.Empty;
        NewWorktreeExistingBranchName = string.Empty;
        NewWorktreePath = Path.Combine(RepoPath, ".worktrees");
        NewWorktreeDialogOpen = true;
    }

    public void CloseNewWorktreeDialog()
    {
        NewWorktreeDialogOpen = false;
        NewWorktreeUseExistingBranch = false;
        NewWorktreeBranchName = string.Empty;
        NewWorktreeExistingBranchName = string.Empty;
        NewWorktreePath = string.Empty;
    }

    // PR Review Actions
    public async Task ApprovePullRequestAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedPullRequest is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _ghService.ApprovePullRequestAsync(RepoPath, SelectedPullRequest.Number, PrReviewComment, cancellationToken);
        if (result.Success)
        {
            PrReviewComment = string.Empty;
            await LoadPullRequestDetailAsync(SelectedPullRequest.Number, cancellationToken);
        }
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task RequestChangesPullRequestAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedPullRequest is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(PrReviewComment))
        {
            ShowBanner("A comment is required when requesting changes", ToastKind.Warning);
            return;
        }

        var result = await _ghService.RequestChangesPullRequestAsync(RepoPath, SelectedPullRequest.Number, PrReviewComment, cancellationToken);
        if (result.Success)
        {
            PrReviewComment = string.Empty;
            await LoadPullRequestDetailAsync(SelectedPullRequest.Number, cancellationToken);
        }
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task CommentOnPullRequestAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedPullRequest is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(PrReviewComment))
        {
            ShowBanner("A comment is required", ToastKind.Warning);
            return;
        }

        var result = await _ghService.CommentOnPullRequestAsync(RepoPath, SelectedPullRequest.Number, PrReviewComment, cancellationToken);
        if (result.Success)
        {
            PrReviewComment = string.Empty;
            await LoadPullRequestDetailAsync(SelectedPullRequest.Number, cancellationToken);
        }
        await HandleOperationAsync(result, cancellationToken);
    }

    // ============ New Methods for 100% Feature Parity ============

    public async Task CreateStashAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.CreateStashAsync(RepoPath, NewStashMessage, StashIncludeUntracked, cancellationToken);
        if (result.Success)
        {
            NewStashMessage = string.Empty;
        }
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task FetchAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        AddToast("Fetching from remote...", ToastKind.Info);
        var result = await _gitWriteService.FetchAsync(RepoPath, null, null, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task FetchSelectedBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedBranch is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        if (!SelectedBranch.IsRemote)
        {
            ShowBanner("Select a remote branch to fetch", ToastKind.Warning);
            return;
        }

        // Parse remote/branch from the name
        var name = SelectedBranch.Name;
        if (name.StartsWith("remotes/", StringComparison.OrdinalIgnoreCase))
        {
            name = name.Substring("remotes/".Length);
        }

        var parts = name.Split('/', 2);
        if (parts.Length < 2)
        {
            ShowBanner("Invalid remote branch format", ToastKind.Error);
            return;
        }

        var result = await _gitWriteService.FetchAsync(RepoPath, parts[0], parts[1], cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task PullAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        AddToast(PullWithRebase ? "Pulling with rebase..." : "Pulling...", ToastKind.Info);
        var result = await _gitWriteService.PullAsync(RepoPath, PullWithRebase, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task MergeSelectedBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedBranch is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        if (SelectedBranch.IsCurrent)
        {
            ShowBanner("Cannot merge the current branch into itself", ToastKind.Error);
            return;
        }

        var result = await _gitWriteService.MergeBranchAsync(RepoPath, SelectedBranch.Name, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task AmendCommitAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var newMessage = !string.IsNullOrWhiteSpace(CommitSummary) ? CommitSummary : null;
        var result = await _gitWriteService.AmendCommitAsync(RepoPath, newMessage, cancellationToken);
        if (result.Success)
        {
            CommitSummary = string.Empty;
            CommitDescription = string.Empty;
            AmendCommit = false;
        }
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task OpenRepoInTerminalAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.OpenRepoInTerminalAsync(RepoPath, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task OpenRepoInBrowserAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            ShowBanner("No repository selected.", ToastKind.Warning);
            return;
        }

        var repoSlug = await _gitReadService.GetRepoSlugAsync(RepoPath, cancellationToken);
        if (string.IsNullOrWhiteSpace(repoSlug))
        {
            ShowBanner("No GitHub URL found for this repo.", ToastKind.Warning);
            return;
        }

        var result = await _ghService.OpenUrlAsync($"https://github.com/{repoSlug}", cancellationToken);
        if (!result.Success)
        {
            ShowBanner(result.Message, ToastKind.Error);
        }
    }

    public void OpenRepositoryManagerPanel()
    {
        var plugin = Plugins.FirstOrDefault(p =>
            string.Equals(p.Id, RepoManagerPluginId, StringComparison.OrdinalIgnoreCase));
        if (plugin is null || !plugin.IsEnabled)
        {
            ShowBanner("Repository Manager plugin is unavailable.", ToastKind.Warning);
            return;
        }

        OpenPluginPanel(plugin);
    }

    public async Task ResetToSelectedCommitAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedCommit is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var mode = ResetMode switch
        {
            "Soft" => GitWriteService.ResetMode.Soft,
            "Hard" => GitWriteService.ResetMode.Hard,
            _ => GitWriteService.ResetMode.Mixed
        };

        var result = await _gitWriteService.ResetToCommitAsync(RepoPath, SelectedCommit.Hash, mode, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    private async Task HandleOperationAsync(OperationResult result, CancellationToken cancellationToken)
    {
        StatusMessage = result.Message;
        AddStatus(result.Message);
        AddToast(result.Message, result.Success ? ToastKind.Success : ToastKind.Error);

        if (result.Success)
        {
            ClearBanner();
        }
        else
        {
            ShowBanner(result.Message, ToastKind.Error);
        }

        if (result.Success)
        {
            await RefreshAsync(cancellationToken);
        }
    }

    public void DismissBanner()
    {
        ClearBanner();
    }

    public void RemoveToast(ToastMessage? toast)
    {
        if (toast is null)
        {
            return;
        }

        Toasts.Remove(toast);
    }

    private void AddToast(string message, ToastKind kind = ToastKind.Info, int durationMs = 4000)
    {
        var toast = new ToastMessage(Guid.NewGuid(), message, kind);
        Toasts.Insert(0, toast);
        while (Toasts.Count > 4)
        {
            Toasts.RemoveAt(Toasts.Count - 1);
        }

        _ = DismissToastAfterAsync(toast, durationMs);
    }

    private async Task DismissToastAfterAsync(ToastMessage toast, int durationMs)
    {
        await Task.Delay(durationMs);
        Dispatcher.UIThread.Post(() =>
        {
            if (Toasts.Contains(toast))
            {
                Toasts.Remove(toast);
            }
        });
    }

    private void ShowBanner(string message, ToastKind kind)
    {
        BannerMessage = message;
        BannerKind = kind;
        IsBannerVisible = true;
    }

    private void ClearBanner()
    {
        BannerMessage = string.Empty;
        IsBannerVisible = false;
    }

    public async Task StageSelectedUnstagedAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedUnstagedFile is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.StageFileAsync(RepoPath, SelectedUnstagedFile.Path, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task UnstageSelectedStagedAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedStagedFile is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.UnstageFileAsync(RepoPath, SelectedStagedFile.Path, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task StageAllAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.StageAllAsync(RepoPath, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task UnstageAllAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.UnstageAllAsync(RepoPath, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task DiscardSelectedUnstagedAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedUnstagedFile is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        // Two-click confirmation
        if (DiscardFileConfirmPath != SelectedUnstagedFile.Path)
        {
            DiscardFileConfirmPath = SelectedUnstagedFile.Path;
            // Auto-clear after 3 seconds
            _ = Task.Delay(3000, cancellationToken).ContinueWith(_ =>
            {
                if (DiscardFileConfirmPath == SelectedUnstagedFile.Path)
                {
                    DiscardFileConfirmPath = null;
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
            return;
        }

        DiscardFileConfirmPath = null;
        var result = await _gitWriteService.DiscardFileAsync(RepoPath, SelectedUnstagedFile, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task DiscardAllUnstagedAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath) || UnstagedFiles.Count == 0)
        {
            return;
        }

        // Two-click confirmation
        if (!DiscardAllConfirm)
        {
            DiscardAllConfirm = true;
            // Auto-clear after 3 seconds
            _ = Task.Delay(3000, cancellationToken).ContinueWith(_ =>
            {
                DiscardAllConfirm = false;
            }, TaskScheduler.FromCurrentSynchronizationContext());
            return;
        }

        DiscardAllConfirm = false;
        foreach (var file in UnstagedFiles.ToList())
        {
            var result = await _gitWriteService.DiscardFileAsync(RepoPath, file, cancellationToken);
            if (!result.Success)
            {
                ShowBanner(result.Message, ToastKind.Error);
                return;
            }
        }

        AddToast("Discarded all changes", ToastKind.Success);
        await LoadWorkingStatusAsync(cancellationToken);
    }

    public void UpdateStagingLineSelection(int hunkIndex, IEnumerable<int> lineIndices)
    {
        var lineSet = new HashSet<int>(lineIndices);
        if (lineSet.Count == 0)
        {
            _selectedStagingLines.Remove(hunkIndex);
        }
        else
        {
            _selectedStagingLines[hunkIndex] = lineSet;
        }

        OnPropertyChanged(nameof(SelectedStagingLineCount));
        OnPropertyChanged(nameof(HasSelectedStagingLines));
    }

    public void ClearStagingLineSelection()
    {
        _selectedStagingLines.Clear();
        DiscardLinesConfirm = false;
        OnPropertyChanged(nameof(SelectedStagingLineCount));
        OnPropertyChanged(nameof(HasSelectedStagingLines));
    }

    public async Task StageSelectedLinesAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedFile is null || string.IsNullOrWhiteSpace(RepoPath) || _selectedStagingLines.Count == 0)
        {
            return;
        }

        var ordered = _selectedStagingLines.OrderByDescending(pair => pair.Key).ToList();
        foreach (var (hunkIndex, lines) in ordered)
        {
            var result = await _gitWriteService.StageLinesAsync(RepoPath, SelectedFile, hunkIndex, lines.ToList(), cancellationToken);
            if (!result.Success)
            {
                ShowBanner(result.Message, ToastKind.Error);
                return;
            }
        }

        ClearStagingLineSelection();
        await LoadWorkingStatusAsync(cancellationToken);
        await LoadStagingDiffAsync(SelectedFile, cancellationToken);
    }

    public async Task UnstageSelectedLinesAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedFile is null || string.IsNullOrWhiteSpace(RepoPath) || _selectedStagingLines.Count == 0)
        {
            return;
        }

        var ordered = _selectedStagingLines.OrderByDescending(pair => pair.Key).ToList();
        foreach (var (hunkIndex, lines) in ordered)
        {
            var result = await _gitWriteService.UnstageLinesAsync(RepoPath, SelectedFile, hunkIndex, lines.ToList(), cancellationToken);
            if (!result.Success)
            {
                ShowBanner(result.Message, ToastKind.Error);
                return;
            }
        }

        ClearStagingLineSelection();
        await LoadWorkingStatusAsync(cancellationToken);
        await LoadStagingDiffAsync(SelectedFile, cancellationToken);
    }

    public async Task DiscardSelectedLinesAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedFile is null || string.IsNullOrWhiteSpace(RepoPath) || _selectedStagingLines.Count == 0)
        {
            return;
        }

        if (!DiscardLinesConfirm)
        {
            DiscardLinesConfirm = true;
            _ = Task.Delay(3000, cancellationToken).ContinueWith(_ =>
            {
                DiscardLinesConfirm = false;
            }, TaskScheduler.FromCurrentSynchronizationContext());
            return;
        }

        DiscardLinesConfirm = false;
        var ordered = _selectedStagingLines.OrderByDescending(pair => pair.Key).ToList();
        foreach (var (hunkIndex, lines) in ordered)
        {
            var result = await _gitWriteService.DiscardLinesAsync(RepoPath, SelectedFile, hunkIndex, lines.ToList(), cancellationToken);
            if (!result.Success)
            {
                ShowBanner(result.Message, ToastKind.Error);
                return;
            }
        }

        ClearStagingLineSelection();
        await LoadWorkingStatusAsync(cancellationToken);
        await LoadStagingDiffAsync(SelectedFile, cancellationToken);
    }

    public async Task StageHunkAsync(int hunkIndex, CancellationToken cancellationToken = default)
    {
        if (SelectedFile is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.StageHunkAsync(RepoPath, SelectedFile, hunkIndex, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task UnstageHunkAsync(int hunkIndex, CancellationToken cancellationToken = default)
    {
        if (SelectedFile is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.UnstageHunkAsync(RepoPath, SelectedFile, hunkIndex, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task DiscardHunkAsync(int hunkIndex, CancellationToken cancellationToken = default)
    {
        if (SelectedFile is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        if (DiscardHunkConfirmIndex != hunkIndex)
        {
            DiscardHunkConfirmIndex = hunkIndex;
            _ = Task.Delay(3000, cancellationToken).ContinueWith(_ =>
            {
                if (DiscardHunkConfirmIndex == hunkIndex)
                {
                    DiscardHunkConfirmIndex = null;
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
            return;
        }

        DiscardHunkConfirmIndex = null;
        var result = await _gitWriteService.DiscardHunkAsync(RepoPath, SelectedFile, hunkIndex, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task<bool> ConfirmStagingDiscardAsync(CancellationToken cancellationToken = default)
    {
        if (DiscardLinesConfirm && _selectedStagingLines.Count > 0)
        {
            await DiscardSelectedLinesAsync(cancellationToken);
            return true;
        }

        if (DiscardHunkConfirmIndex is int hunkIndex)
        {
            await DiscardHunkAsync(hunkIndex, cancellationToken);
            return true;
        }

        if (DiscardAllConfirm)
        {
            await DiscardAllUnstagedAsync(cancellationToken);
            return true;
        }

        if (!string.IsNullOrWhiteSpace(DiscardFileConfirmPath) &&
            SelectedUnstagedFile is not null &&
            string.Equals(SelectedUnstagedFile.Path, DiscardFileConfirmPath, StringComparison.Ordinal))
        {
            await DiscardSelectedUnstagedAsync(cancellationToken);
            return true;
        }

        return false;
    }

    public void ClearStagingDiscardConfirm()
    {
        DiscardLinesConfirm = false;
        DiscardAllConfirm = false;
        DiscardHunkConfirmIndex = null;
        DiscardFileConfirmPath = null;
    }

    public async Task StartEditSelectedFileAsync(CancellationToken cancellationToken = default)
    {
        if (!CanEditSelectedFile || SelectedFile is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        if (IsEditingStagingFile)
        {
            return;
        }

        ClearStagingLineSelection();
        IsLoadingStagingEdit = true;
        try
        {
            var content = await _gitReadService.GetWorkingFileContentAsync(RepoPath, SelectedFile.Path, cancellationToken);
            if (content is null)
            {
                ShowBanner("Could not load file content.", ToastKind.Error);
                return;
            }

            StagingEditContent = content;
            IsEditingStagingFile = true;
        }
        finally
        {
            IsLoadingStagingEdit = false;
        }
    }

    public void CancelEditSelectedFile()
    {
        IsEditingStagingFile = false;
        StagingEditContent = string.Empty;
        IsLoadingStagingEdit = false;
        IsSavingStagingEdit = false;
    }

    public async Task SaveEditSelectedFileAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedFile is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        IsSavingStagingEdit = true;
        try
        {
            var result = await _gitWriteService.SaveWorkingFileContentAsync(RepoPath, SelectedFile.Path, StagingEditContent, cancellationToken);
            if (!result.Success)
            {
                ShowBanner(result.Message, ToastKind.Error);
                return;
            }

            AddToast(result.Message, ToastKind.Success);
            IsEditingStagingFile = false;
            StagingEditContent = string.Empty;

            await LoadWorkingStatusAsync(cancellationToken);
            await LoadStagingDiffAsync(SelectedFile, cancellationToken);
        }
        finally
        {
            IsSavingStagingEdit = false;
        }
    }

    public async Task CommitAsync(bool force = false, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        // If creating new branch, create it first
        if (CreateNewBranch && !string.IsNullOrWhiteSpace(NewBranchName))
        {
            var fullBranchName = $"{NewBranchFolder}/{NewBranchName}";
            AddToast($"Creating branch {fullBranchName}...", ToastKind.Info);
            var branchResult = await _gitWriteService.CreateBranchAsync(RepoPath, fullBranchName, true, cancellationToken);
            if (!branchResult.Success)
            {
                ShowBanner($"Failed to create branch: {branchResult.Message}", ToastKind.Error);
                return;
            }
        }

        var result = await _gitWriteService.CommitAsync(RepoPath, CommitSummary, CommitDescription, false, cancellationToken);
        if (!result.Success)
        {
            await HandleOperationAsync(result, cancellationToken);
            return;
        }

        var targetBranch = CreateNewBranch && !string.IsNullOrWhiteSpace(NewBranchName)
            ? $"{NewBranchFolder}/{NewBranchName}"
            : CurrentBranchName;

        // Push after commit if enabled
        if (PushAfterCommit && !string.IsNullOrWhiteSpace(targetBranch))
        {
            AddToast("Pushing to remote...", ToastKind.Info);
            var pushResult = await _gitWriteService.PushBranchAsync(RepoPath, targetBranch, true, cancellationToken);
            if (!pushResult.Success)
            {
                ShowBanner($"Committed but push failed: {pushResult.Message}", ToastKind.Warning);
                await HandleOperationAsync(result, cancellationToken);
                return;
            }

            // Create PR if enabled
            if (CreatePullRequest)
            {
                AddToast("Creating pull request...", ToastKind.Info);
                var prTitle = !string.IsNullOrWhiteSpace(PrTitle) ? PrTitle : CommitSummary;
                var prResult = await _ghService.CreatePullRequestAsync(RepoPath, prTitle, PrBody, targetBranch, PrDraft, cancellationToken);
                if (prResult.Success)
                {
                    AddToast($"Committed, pushed, and created PR for {targetBranch}", ToastKind.Success);
                }
                else
                {
                    ShowBanner($"Committed and pushed, but PR creation failed: {prResult.Message}", ToastKind.Warning);
                }
            }
            else
            {
                AddToast($"Committed and pushed to {targetBranch}", ToastKind.Success);
            }
        }
        else
        {
            AddToast(result.Message, ToastKind.Success);
        }

        // Reset form
        CommitSummary = string.Empty;
        CommitDescription = string.Empty;
        if (CreateNewBranch)
        {
            CreateNewBranch = false;
            NewBranchName = string.Empty;
        }
        if (CreatePullRequest)
        {
            CreatePullRequest = false;
            PrTitle = string.Empty;
            PrBody = string.Empty;
            PrDraft = false;
        }

        await RefreshAsync(cancellationToken);
    }

    public async Task PullAndCommitAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.PullAndCommitAsync(RepoPath, CommitSummary, CommitDescription, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    private async Task LoadStagingDiffAsync(WorkingFile file, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        IsLoadingStagingDiff = true;
        ClearStagingLineSelection();
        DiscardHunkConfirmIndex = null;
        StagingDiffHunks.Clear();

        SelectedFileDiff = await _gitReadService.GetStagingFileDiffAsync(RepoPath!, file, cancellationToken)
            ?? new StagingFileDiff(file.Path, null, StagingFileDiffStatus.Modified, false, 0, 0, Array.Empty<StagingDiffHunk>());

        if (SelectedFileDiff is not null)
        {
            for (var i = 0; i < SelectedFileDiff.Hunks.Count; i++)
            {
                StagingDiffHunks.Add(new StagingDiffHunkViewModel(i, SelectedFileDiff.Hunks[i]));
            }
        }

        OnPropertyChanged(nameof(DiffAdditions));
        OnPropertyChanged(nameof(DiffDeletions));
        IsLoadingStagingDiff = false;
    }

    private void UpdateCanCommit()
    {
        CanCommit = !string.IsNullOrWhiteSpace(CommitSummary) && StagedFiles.Count > 0 && !IsLoading;
        OnPropertyChanged(nameof(CommitButtonText));
        OnPropertyChanged(nameof(TargetBranch));
        OnPropertyChanged(nameof(NewBranchFullName));
        OnPropertyChanged(nameof(ShowCreatePROption));
    }

    private void UpdateStagingStats()
    {
        OnPropertyChanged(nameof(TotalAdditions));
        OnPropertyChanged(nameof(TotalDeletions));
        OnPropertyChanged(nameof(SelectedFile));
        OnPropertyChanged(nameof(DiffAdditions));
        OnPropertyChanged(nameof(DiffDeletions));
        OnPropertyChanged(nameof(CanEditSelectedFile));
    }

    private static bool IsDeletedStatus(string status)
    {
        return string.Equals(status, "D", StringComparison.OrdinalIgnoreCase);
    }

    private static readonly string[] AiAuthorTokens = new[]
    {
        "bot",
        "github-actions",
        "dependabot",
        "renovate",
        "copilot",
        "codecov",
        "netlify"
    };

    private static bool IsAiAuthor(string author)
    {
        if (string.IsNullOrWhiteSpace(author))
        {
            return false;
        }

        foreach (var token in AiAuthorTokens)
        {
            if (author.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateSidebarExpandedState()
    {
        OnPropertyChanged(nameof(SidebarAnyExpanded));
        OnPropertyChanged(nameof(SidebarAllExpanded));
        OnPropertyChanged(nameof(SidebarExpandAllText));
    }

    public void ToggleSidebarSections()
    {
        var next = !SidebarAllExpanded;
        SidebarPullRequestsExpanded = next;
        SidebarBranchesExpanded = next;
        SidebarRemotesExpanded = next;
        SidebarWorktreesExpanded = next;
        SidebarStashesExpanded = next;
        SidebarReposExpanded = next;
    }

    partial void OnCommitSummaryChanged(string value)
    {
        UpdateCanCommit();
    }

    partial void OnCreateNewBranchChanged(bool value)
    {
        UpdateCanCommit();
    }

    partial void OnNewBranchNameChanged(string value)
    {
        UpdateCanCommit();
    }

    partial void OnNewBranchFolderChanged(string value)
    {
        UpdateCanCommit();
    }

    partial void OnPushAfterCommitChanged(bool value)
    {
        UpdateCanCommit();
    }

    partial void OnCreatePullRequestChanged(bool value)
    {
        UpdateCanCommit();
    }

    partial void OnSidebarPullRequestsExpandedChanged(bool value)
    {
        UpdateSidebarExpandedState();
    }

    partial void OnSidebarBranchesExpandedChanged(bool value)
    {
        UpdateSidebarExpandedState();
    }

    partial void OnSidebarRemotesExpandedChanged(bool value)
    {
        UpdateSidebarExpandedState();
    }

    partial void OnSidebarWorktreesExpandedChanged(bool value)
    {
        UpdateSidebarExpandedState();
    }

    partial void OnSidebarStashesExpandedChanged(bool value)
    {
        UpdateSidebarExpandedState();
    }

    partial void OnSidebarReposExpandedChanged(bool value)
    {
        UpdateSidebarExpandedState();
    }

    partial void OnRepoSearchChanged(string value)
    {
        ApplyRepoFilters();
    }

    partial void OnSelectedStagedFileChanged(WorkingFile? value)
    {
        UpdateStagingStats();
        CancelEditSelectedFile();
        
        if (value is null)
        {
            return;
        }

        SetEditorTabFromSelection(ChangesTabIndex);

        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        _ = LoadStagingDiffAsync(value, CancellationToken.None);
    }

    partial void OnSelectedUnstagedFileChanged(WorkingFile? value)
    {
        UpdateStagingStats();
        CancelEditSelectedFile();
        
        if (value is null)
        {
            return;
        }

        SetEditorTabFromSelection(ChangesTabIndex);

        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        _ = LoadStagingDiffAsync(value, CancellationToken.None);
    }

    partial void OnBehindCountChanged(int value)
    {
        OnPropertyChanged(nameof(IsBehind));
    }

    partial void OnSelectedStashChanged(StashInfo? value)
    {
        SelectedStashFile = null;
        StashDiffText = string.Empty;
        IsLoadingStashDiff = false;
        StashFiles.Clear();

        if (value is null)
        {
            return;
        }

        SetEditorTabFromSelection(StashesTabIndex);

        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        _ = LoadStashFilesAsync(value, CancellationToken.None);
    }

    partial void OnSelectedStashFileChanged(StashFile? value)
    {
        if (value is null || SelectedStash is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            StashDiffText = string.Empty;
            IsLoadingStashDiff = false;
            return;
        }

        _ = LoadStashDiffAsync(SelectedStash.Reference, value.Path, CancellationToken.None);
    }

    private async Task LoadStashFilesAsync(StashInfo stash, CancellationToken cancellationToken)
    {
        StashFiles.Clear();
        var files = await _gitReadService.GetStashFilesAsync(RepoPath!, stash.Reference, cancellationToken);
        foreach (var file in files)
        {
            StashFiles.Add(file);
        }
    }

    private async Task LoadStashDiffAsync(string stashRef, string filePath, CancellationToken cancellationToken)
    {
        IsLoadingStashDiff = true;
        try
        {
            StashDiffText = await _gitReadService.GetStashFileDiffAsync(RepoPath!, stashRef, filePath, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load stash diff.");
            StashDiffText = string.Empty;
        }
        finally
        {
            IsLoadingStashDiff = false;
        }
    }

    public async Task ApplySelectedStashAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedStash is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.ApplyStashAsync(RepoPath, SelectedStash.Reference, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task PopSelectedStashAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedStash is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.PopStashAsync(RepoPath, SelectedStash.Reference, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task DropSelectedStashAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedStash is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.DropStashAsync(RepoPath, SelectedStash.Reference, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task StashToBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedStash is null || string.IsNullOrWhiteSpace(RepoPath) || string.IsNullOrWhiteSpace(StashTargetBranch))
        {
            return;
        }

        var result = await _gitWriteService.StashToBranchAsync(RepoPath, SelectedStash.Reference, StashTargetBranch, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task ApplyStashToBranchAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedStash is null || string.IsNullOrWhiteSpace(RepoPath) || string.IsNullOrWhiteSpace(StashTargetBranch))
        {
            return;
        }

        var result = await _gitWriteService.ApplyStashToBranchAsync(RepoPath, SelectedStash.Reference, StashTargetBranch, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    partial void OnSelectedPullRequestChanged(PullRequestInfo? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            ClearPullRequestDetail();
            return;
        }

        SetEditorTabFromSelection(PullRequestsTabIndex);
        _ = LoadPullRequestDetailAsync(value.Number, CancellationToken.None);
    }

    partial void OnSelectedPullRequestFileChanged(PullRequestFile? value)
    {
        SelectedPullRequestFileDiff = null;
        SelectedPullRequestFileComments.Clear();

        if (value is null || PullRequestDetail is null)
        {
            return;
        }

        _ = LoadPullRequestFileDiffAsync(value, CancellationToken.None);
        UpdateSelectedPullRequestFileComments(value.Path);
    }

    partial void OnSelectedBranchChanged(BranchInfo? value)
    {
        if (value is not null)
        {
            SetEditorTabFromSelection(BranchesTabIndex);
        }

        UpdateBranchDetail();
        _ = LoadBranchDiffAsync(CancellationToken.None);
    }

    partial void OnSelectedWorktreeChanged(WorktreeInfo? value)
    {
        if (value is not null)
        {
            SetEditorTabFromSelection(WorktreesTabIndex);
        }
    }

    partial void OnBranchDiffModeChanged(string value)
    {
        _ = LoadBranchDiffAsync(CancellationToken.None);
    }

    private async Task LoadPullRequestDetailAsync(int number, CancellationToken cancellationToken)
    {
        PullRequestDetail = await _ghService.GetPullRequestDetailAsync(RepoPath!, number, cancellationToken);
        if (PullRequestDetail is null)
        {
            PullRequestDetailText = "Unable to load PR details.";
            PullRequestErrorMessage = "Unable to load PR details.";
            IsPullRequestErrorVisible = true;
            ClearPullRequestDetail();
            return;
        }

        PullRequestErrorMessage = string.Empty;
        IsPullRequestErrorVisible = false;

        PullRequestDetailText = $"#{PullRequestDetail.Number} {PullRequestDetail.Title}\n" +
                                $"{PullRequestDetail.HeadRef} → {PullRequestDetail.BaseRef}\n" +
                                $"{PullRequestDetail.Additions} additions, {PullRequestDetail.Deletions} deletions\n" +
                                $"{PullRequestDetail.FilesChanged} files changed\n" +
                                $"Review: {PullRequestDetail.ReviewDecision}\n\n" +
                                PullRequestDetail.Body;

        PullRequestFiles.Clear();
        foreach (var file in PullRequestDetail.Files)
        {
            PullRequestFiles.Add(file);
        }

        PullRequestCommits.Clear();
        foreach (var commit in PullRequestDetail.Commits)
        {
            PullRequestCommits.Add(commit);
        }

        PullRequestTimeline.Clear();
        foreach (var comment in PullRequestDetail.Comments)
        {
            PullRequestTimeline.Add(new PullRequestTimelineItem("comment", comment.Author, comment.Body, null, comment.CreatedAt));
        }

        foreach (var review in PullRequestDetail.Reviews)
        {
            PullRequestTimeline.Add(new PullRequestTimelineItem("review", review.Author, review.Body, review.State, review.SubmittedAt));
        }

        var ordered = PullRequestTimeline.OrderByDescending(item => item.Date).ToList();
        PullRequestTimeline.Clear();
        foreach (var item in ordered)
        {
            PullRequestTimeline.Add(item);
        }

        PullRequestThreads.Clear();
        foreach (var group in PullRequestTimeline.GroupBy(item => item.Author))
        {
            PullRequestThreads.Add(new PullRequestThread(group.Key, group.ToList()));
        }

        await LoadPullRequestReviewCommentsAsync(number, cancellationToken);

        ApplyPullRequestDetailFilters();
    }

    private async Task LoadPullRequestFileDiffAsync(PullRequestFile file, CancellationToken cancellationToken)
    {
        if (PullRequestDetail is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        IsLoadingPullRequestFileDiff = true;
        try
        {
            if (_pullRequestDiff is null)
            {
                var raw = await _ghService.GetPullRequestDiffAsync(RepoPath!, PullRequestDetail.HeadRef, cancellationToken);
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    _pullRequestDiff = _gitReadService.ParseDiffToCommitDiff($"pr-{PullRequestDetail.Number}", raw);
                }
            }

            SelectedPullRequestFileDiff = _pullRequestDiff?.Files
                .FirstOrDefault(diff => string.Equals(diff.Path, file.Path, StringComparison.Ordinal));
        }
        finally
        {
            IsLoadingPullRequestFileDiff = false;
        }
    }

    private void UpdateSelectedPullRequestFileComments(string? path)
    {
        SelectedPullRequestFileComments.Clear();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        foreach (var comment in PullRequestReviewComments)
        {
            if (!ShowAiPullRequestComments && IsAiAuthor(comment.Author))
            {
                continue;
            }

            if (string.Equals(comment.Path, path, StringComparison.Ordinal))
            {
                SelectedPullRequestFileComments.Add(comment);
            }
        }
    }

    private async Task LoadPullRequestReviewCommentsAsync(int number, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var repoSlug = await _gitReadService.GetRepoSlugAsync(RepoPath, cancellationToken);
        if (string.IsNullOrWhiteSpace(repoSlug))
        {
            return;
        }

        var comments = await _ghService.GetPullRequestReviewCommentsAsync(repoSlug, number, cancellationToken);
        PullRequestReviewComments.Clear();
        foreach (var comment in comments)
        {
            PullRequestReviewComments.Add(comment);
        }
    }

    private void ClearPullRequestDetail()
    {
        PullRequestDetail = null;
        PullRequestDetailText = string.Empty;
        PullRequestFiles.Clear();
        FilteredPullRequestFiles.Clear();
        PullRequestCommits.Clear();
        FilteredPullRequestCommits.Clear();
        PullRequestTimeline.Clear();
        FilteredPullRequestTimeline.Clear();
        PullRequestThreads.Clear();
        FilteredPullRequestThreads.Clear();
        PullRequestReviewComments.Clear();
        FilteredPullRequestReviewComments.Clear();
        PullRequestFileThreads.Clear();
        FilteredPullRequestFileThreads.Clear();
        SelectedPullRequestFileComments.Clear();
        SelectedPullRequestFile = null;
        SelectedPullRequestFileDiff = null;
        IsLoadingPullRequestFileDiff = false;
        _pullRequestDiff = null;
    }

    partial void OnPullRequestFileSearchChanged(string value)
    {
        ApplyPullRequestDetailFilters();
    }

    partial void OnPullRequestCommitSearchChanged(string value)
    {
        ApplyPullRequestDetailFilters();
    }

    partial void OnPullRequestConversationSearchChanged(string value)
    {
        ApplyPullRequestDetailFilters();
    }

    partial void OnShowAiPullRequestCommentsChanged(bool value)
    {
        ApplyPullRequestDetailFilters();
    }

    private void ApplyPullRequestDetailFilters()
    {
        var fileFilter = PullRequestFileSearch.Trim();
        var commitFilter = PullRequestCommitSearch.Trim();
        var convoFilter = PullRequestConversationSearch.Trim();

        FilteredPullRequestFiles.Clear();
        foreach (var file in PullRequestFiles)
        {
            if (string.IsNullOrWhiteSpace(fileFilter) || file.Path.Contains(fileFilter, StringComparison.OrdinalIgnoreCase))
            {
                FilteredPullRequestFiles.Add(file);
            }
        }

        FilteredPullRequestCommits.Clear();
        foreach (var commit in PullRequestCommits)
        {
            if (string.IsNullOrWhiteSpace(commitFilter) ||
                commit.Message.Contains(commitFilter, StringComparison.OrdinalIgnoreCase) ||
                commit.Sha.Contains(commitFilter, StringComparison.OrdinalIgnoreCase) ||
                commit.Author.Contains(commitFilter, StringComparison.OrdinalIgnoreCase))
            {
                FilteredPullRequestCommits.Add(commit);
            }
        }

        FilteredPullRequestTimeline.Clear();
        foreach (var item in PullRequestTimeline)
        {
            if (!ShowAiPullRequestComments && IsAiAuthor(item.Author))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(convoFilter) ||
                item.Author.Contains(convoFilter, StringComparison.OrdinalIgnoreCase) ||
                item.Body.Contains(convoFilter, StringComparison.OrdinalIgnoreCase) ||
                (item.State?.Contains(convoFilter, StringComparison.OrdinalIgnoreCase) ?? false))
            {
                FilteredPullRequestTimeline.Add(item);
            }
        }

        FilteredPullRequestThreads.Clear();
        foreach (var group in FilteredPullRequestTimeline.GroupBy(item => item.Author))
        {
            FilteredPullRequestThreads.Add(new PullRequestThread(group.Key, group.ToList()));
        }

        FilteredPullRequestReviewComments.Clear();
        foreach (var comment in PullRequestReviewComments)
        {
            if (!ShowAiPullRequestComments && IsAiAuthor(comment.Author))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(fileFilter) || comment.Path.Contains(fileFilter, StringComparison.OrdinalIgnoreCase))
            {
                FilteredPullRequestReviewComments.Add(comment);
            }
        }

        PullRequestFileThreads.Clear();
        foreach (var file in PullRequestFiles)
        {
            var fileComments = PullRequestReviewComments
                .Where(c => string.Equals(c.Path, file.Path, StringComparison.OrdinalIgnoreCase) &&
                            (ShowAiPullRequestComments || !IsAiAuthor(c.Author)))
                .ToList();
            PullRequestFileThreads.Add(new PullRequestFileThread(file.Path, file.Additions, file.Deletions, fileComments));
        }

        FilteredPullRequestFileThreads.Clear();
        foreach (var file in PullRequestFileThreads)
        {
            if (string.IsNullOrWhiteSpace(fileFilter) || file.Path.Contains(fileFilter, StringComparison.OrdinalIgnoreCase))
            {
                FilteredPullRequestFileThreads.Add(file);
            }
        }

        if (SelectedPullRequestFile is not null)
        {
            UpdateSelectedPullRequestFileComments(SelectedPullRequestFile.Path);
        }
    }

    partial void OnBranchCommitSearchChanged(string value)
    {
        ApplyBranchCommitFilters();
    }

    private void UpdateBranchDetail()
    {
        BranchCommits.Clear();
        FilteredBranchCommits.Clear();

        if (SelectedBranch is null)
        {
            return;
        }

        var branchName = SelectedBranch.Name ?? string.Empty;
        var normalized = branchName.StartsWith("remotes/", StringComparison.OrdinalIgnoreCase)
            ? branchName.Substring("remotes/".Length)
            : branchName;
        var shortName = normalized.Split('/').LastOrDefault() ?? normalized;

        foreach (var commit in Commits)
        {
            if (commit.Refs.Any(r =>
                    r.Contains(branchName, StringComparison.OrdinalIgnoreCase) ||
                    r.Contains(normalized, StringComparison.OrdinalIgnoreCase) ||
                    r.Contains(shortName, StringComparison.OrdinalIgnoreCase)))
            {
                BranchCommits.Add(commit);
            }
        }

        ApplyBranchCommitFilters();
    }

    private void ApplyBranchCommitFilters()
    {
        var filter = BranchCommitSearch.Trim();
        FilteredBranchCommits.Clear();

        foreach (var commit in BranchCommits)
        {
            if (string.IsNullOrWhiteSpace(filter) ||
                commit.Subject.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                commit.Author.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                commit.ShortHash.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                FilteredBranchCommits.Add(commit);
            }
        }
    }

    private async Task LoadBranchDiffAsync(CancellationToken cancellationToken)
    {
        if (SelectedBranch is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            BranchDiffText = string.Empty;
            BranchDiff = null;
            BranchDiffConflictCount = 0;
            BranchErrorMessage = string.Empty;
            IsBranchErrorVisible = false;
            return;
        }

        IsLoadingBranchDiff = true;
        try
        {
            var baseBranch = await _gitReadService.ResolveBaseBranchAsync(RepoPath!, cancellationToken)
                            ?? (string.IsNullOrWhiteSpace(CurrentBranchName) ? "HEAD" : CurrentBranchName);
            var targetBranch = SelectedBranch.Name;
            var mode = BranchDiffMode;

            string diff;
            if (mode.Contains("PR", StringComparison.OrdinalIgnoreCase))
            {
                var preview = await _gitReadService.GetBranchMergePreviewAsync(RepoPath!, baseBranch, targetBranch, cancellationToken);
                diff = preview.Diff;
                BranchDiffConflictCount = preview.ConflictFiles.Count;
            }
            else if (mode.Contains("Three", StringComparison.OrdinalIgnoreCase))
            {
                diff = await _gitReadService.GetBranchDiffAsync(RepoPath!, baseBranch, targetBranch, useThreeDot: true, cancellationToken);
                BranchDiffConflictCount = 0;
            }
            else
            {
                diff = await _gitReadService.GetBranchDiffAsync(RepoPath!, baseBranch, targetBranch, useThreeDot: false, cancellationToken);
                BranchDiffConflictCount = 0;
            }

            BranchDiffText = diff;
            BranchDiff = _gitReadService.ParseDiffToCommitDiff($"{baseBranch}->{targetBranch}", diff);
            BranchErrorMessage = string.Empty;
            IsBranchErrorVisible = false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load branch diff.");
            BranchDiffText = "Failed to load branch diff.";
            BranchDiff = null;
            BranchDiffConflictCount = 0;
            BranchErrorMessage = "Failed to load branch diff.";
            IsBranchErrorVisible = true;
        }
        finally
        {
            IsLoadingBranchDiff = false;
        }
    }

    partial void OnBranchDiffChanged(CommitDiff? value)
    {
        HasBranchDiff = value is not null;
    }


    public async Task CheckoutSelectedPullRequestAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedPullRequest is null)
        {
            return;
        }

        var result = await _ghService.CheckoutPullRequestAsync(SelectedPullRequest.Number, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task MergeSelectedPullRequestAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedPullRequest is null)
        {
            return;
        }

        var result = await _ghService.MergePullRequestAsync(SelectedPullRequest.Number, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task OpenSelectedPullRequestAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedPullRequest is null)
        {
            return;
        }

        var result = await _ghService.OpenUrlAsync(SelectedPullRequest.Url, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task OpenSelectedPullRequestFileAsync(CancellationToken cancellationToken = default)
    {
        if (PullRequestDetail is null || string.IsNullOrWhiteSpace(PullRequestDetail.Url))
        {
            return;
        }

        var url = $"{PullRequestDetail.Url}/files";
        if (SelectedPullRequestFile is not null)
        {
            var slug = Regex.Replace(SelectedPullRequestFile.Path, "[^a-zA-Z0-9]", string.Empty);
            if (!string.IsNullOrWhiteSpace(slug))
            {
                url = $"{url}#diff-{slug}";
            }
        }

        var result = await _ghService.OpenUrlAsync(url, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task OpenExternalUrlAsync(string? url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        var result = await _ghService.OpenUrlAsync(url, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task RefreshAnalyticsAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        await LoadAnalyticsAsync(cancellationToken);
        AddStatus("Analytics refreshed.");
    }

    public async Task RefreshMailmapAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        await LoadMailmapAsync(cancellationToken);
        AddStatus("Mailmap refreshed.");
    }

    public async Task AddMailmapEntryAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath) || SelectedMailmapCanonical is null || SelectedMailmapAlias is null)
        {
            MailmapStatus = "Select both canonical and alias identities.";
            return;
        }

        if (string.Equals(SelectedMailmapCanonical.Email, SelectedMailmapAlias.Email, StringComparison.OrdinalIgnoreCase))
        {
            MailmapStatus = "Canonical and alias identities must be different.";
            return;
        }

        var entry = new MailmapEntry(
            SelectedMailmapCanonical.Name,
            SelectedMailmapCanonical.Email,
            SelectedMailmapAlias.Name,
            SelectedMailmapAlias.Email);

        var result = await _mailmapService.AddMailmapEntriesAsync(RepoPath, new[] { entry }, cancellationToken);
        MailmapStatus = result.Message;
        AddStatus(result.Message);
        await LoadMailmapAsync(cancellationToken);
    }

    public async Task RemoveMailmapEntryAsync(MailmapEntry entry, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _mailmapService.RemoveMailmapEntryAsync(RepoPath, entry, cancellationToken);
        MailmapStatus = result.Message;
        AddStatus(result.Message);
        await LoadMailmapAsync(cancellationToken);
    }

    public async Task ApplyMailmapSuggestionAsync(MailmapSuggestion suggestion, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var entries = suggestion.Aliases
            .Select(alias => new MailmapEntry(
                suggestion.CanonicalName,
                suggestion.CanonicalEmail,
                alias.Name,
                alias.Email))
            .ToList();

        if (entries.Count == 0)
        {
            return;
        }

        var result = await _mailmapService.AddMailmapEntriesAsync(RepoPath, entries, cancellationToken);
        MailmapStatus = result.Message;
        AddStatus(result.Message);
        await LoadMailmapAsync(cancellationToken);
    }

    public async Task RefreshErdAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        await LoadErdAsync(cancellationToken);
        AddStatus("ERD parsed.");
    }

    public async Task RefreshPreviewProvidersAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        await LoadPreviewProvidersAsync(cancellationToken);
        AddStatus("Preview providers refreshed.");
    }

    public async Task AutoPreviewAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _previewService.AutoPreviewAsync(RepoPath, cancellationToken);
        PreviewStatus = result.Message;
        PreviewUrl = result.Url ?? string.Empty;
        AddStatus(result.Message);
    }

    public async Task PreviewWithSelectedProviderAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath) || SelectedPreviewProvider is null)
        {
            return;
        }

        var result = await _previewService.PreviewWithProviderAsync(RepoPath, SelectedPreviewProvider.Id, cancellationToken);
        PreviewStatus = result.Message;
        PreviewUrl = result.Url ?? string.Empty;
        AddStatus(result.Message);
    }

    public async Task OpenPreviewUrlAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(PreviewUrl))
        {
            return;
        }

        var result = await _ghService.OpenUrlAsync(PreviewUrl, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    private void ApplyBranchFilterSort()
    {
        IEnumerable<BranchInfo> query = Branches;

        if (!string.IsNullOrWhiteSpace(BranchSearch))
        {
            var search = BranchSearch.Trim().ToLowerInvariant();
            query = query.Where(branch => branch.Name.ToLowerInvariant().Contains(search));
        }

        query = BranchFilter switch
        {
            BranchFilterOption.LocalOnly => query.Where(branch => !branch.IsRemote && branch.IsLocalOnly),
            BranchFilterOption.Unmerged => query.Where(branch => !branch.IsMerged && !branch.IsRemote),
            _ => query
        };

        query = BranchSort switch
        {
            BranchSortOption.LastCommit => query.OrderByDescending(branch => branch.LastCommitDate ?? DateTimeOffset.MinValue),
            BranchSortOption.FirstCommit => query.OrderBy(branch => branch.FirstCommitDate ?? DateTimeOffset.MaxValue),
            BranchSortOption.MostCommits => query.OrderByDescending(branch => branch.CommitCount),
            _ => query.OrderBy(branch => branch.Name)
        };

        FilteredBranches.Clear();
        FilteredLocalBranches.Clear();
        FilteredRemoteBranches.Clear();

        foreach (var branch in query)
        {
            FilteredBranches.Add(branch);
            if (branch.IsRemote)
            {
                FilteredRemoteBranches.Add(branch);
            }
            else
            {
                FilteredLocalBranches.Add(branch);
            }
        }

        var filterParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(BranchSearch))
        {
            filterParts.Add($"\"{BranchSearch.Trim()}\"");
        }

        if (BranchFilter == BranchFilterOption.LocalOnly)
        {
            filterParts.Add("Local Only");
        }
        else if (BranchFilter == BranchFilterOption.Unmerged)
        {
            filterParts.Add("Unmerged");
        }

        BranchActiveFilter = filterParts.Count > 0 ? string.Join(" · ", filterParts) : string.Empty;
    }

    partial void OnBranchFilterChanged(BranchFilterOption value)
    {
        ApplyBranchFilterSort();
    }

    partial void OnBranchSortChanged(BranchSortOption value)
    {
        ApplyBranchFilterSort();
    }

    partial void OnBranchSearchChanged(string value)
    {
        ApplyBranchFilterSort();
    }

    partial void OnPullRequestSearchChanged(string value)
    {
        ApplyPullRequestFilters();
    }

    partial void OnPullRequestFilterChanged(PullRequestFilterOption value)
    {
        ApplyPullRequestFilters();
    }

    partial void OnPullRequestSortChanged(PullRequestSortOption value)
    {
        ApplyPullRequestFilters();
    }

    partial void OnWorktreeSearchChanged(string value)
    {
        ApplyWorktreeFilters();
    }

    partial void OnWorktreeParentFilterChanged(string value)
    {
        ApplyWorktreeFilters();
    }

    partial void OnWorktreeSortChanged(WorktreeSortOption value)
    {
        ApplyWorktreeFilters();
    }

    partial void OnStashSearchChanged(string value)
    {
        ApplyStashFilters();
    }

    partial void OnStashFilterChanged(StashFilterOption value)
    {
        ApplyStashFilters();
    }

    partial void OnStashSortChanged(StashSortOption value)
    {
        ApplyStashFilters();
    }

    partial void OnPluginFilterChanged(PluginFilterOption value)
    {
        ApplyPluginFilters();
    }

    partial void OnPluginSearchChanged(string value)
    {
        ApplyPluginFilters();
    }

    partial void OnSelectedPluginChanged(PluginSettingsEntry? value)
    {
        LoadSelectedPluginConfig();
    }

    partial void OnActivePluginAppIdChanged(string? value)
    {
        UpdateActivePluginApp();
    }

    partial void OnActivePluginNavItemIdChanged(string? value)
    {
        foreach (var item in ActivePluginNavigation)
        {
            item.IsActive = !string.IsNullOrWhiteSpace(value) &&
                string.Equals(item.Id, value, StringComparison.OrdinalIgnoreCase);
        }
    }

    partial void OnRepoPathChanged(string? value)
    {
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    partial void OnPluginSettingsOpenChanged(bool value)
    {
        if (!value)
        {
            SelectedPlugin = null;
            PluginInstallDialogOpen = false;
            PluginInstallError = string.Empty;
        }
    }

    partial void OnPluginConfigSavingChanged(bool value)
    {
        OnPropertyChanged(nameof(PluginConfigCanSave));
    }

    partial void OnCommitSearchChanged(string value)
    {
        ApplyCommitFilters();
    }

    partial void OnCommitFilterChanged(CommitFilterOption value)
    {
        ApplyCommitFilters();
    }

    partial void OnCommitSortChanged(CommitSortOption value)
    {
        ApplyCommitFilters();
    }

    partial void OnSelectedCommitChanged(CommitInfo? value)
    {
        if (value is not null)
        {
            SetEditorTabFromSelection(CommitsTabIndex);
        }

        _ = LoadSelectedCommitDiffAsync(value);
    }

    partial void OnGraphGraphWidthChanged(double value)
    {
        if (_suppressGraphSettingsSave || !_graphSettingsLoaded)
        {
            return;
        }

        _ = SaveGraphColumnSettingsAsync();
    }

    partial void OnGraphRefsWidthChanged(double value)
    {
        if (_suppressGraphSettingsSave || !_graphSettingsLoaded)
        {
            return;
        }

        _refsWidthAuto = false;
        _ = SaveGraphColumnSettingsAsync();
    }

    partial void OnGraphMessageWidthChanged(double value)
    {
        if (_suppressGraphSettingsSave || !_graphSettingsLoaded)
        {
            return;
        }

        _ = SaveGraphColumnSettingsAsync();
    }

    partial void OnGraphMetaWidthChanged(double value)
    {
        if (_suppressGraphSettingsSave || !_graphSettingsLoaded)
        {
            return;
        }

        _metaWidthAuto = false;
        _ = SaveGraphColumnSettingsAsync();
    }

    partial void OnActiveCanvasIndexChanged(int value)
    {
        if (_suppressCanvasSettingsSave || !_canvasSettingsLoaded)
        {
            return;
        }

        _suppressCanvasSettingsSave = true;
        ActiveCanvasId = IndexToCanvasId(value);
        _suppressCanvasSettingsSave = false;

        _ = SaveCanvasSettingsAsync();
    }

    partial void OnFocusEditorTabIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsSettingsActive));

        if (_suppressEditorHistory)
        {
            UpdateEditorHistoryNavigation();
            return;
        }

        RecordEditorHistory(value);
    }

    partial void OnIsLoadingChanged(bool value)
    {
        OnPropertyChanged(nameof(IsRefreshSpinning));
        OnPropertyChanged(nameof(CanRefresh));
        OnPropertyChanged(nameof(RefreshButtonLabel));
    }

    partial void OnSwitchingRepoPathChanged(string? value)
    {
        UpdateRepoSwitchingState();
        OnPropertyChanged(nameof(IsSwitchingRepo));
        OnPropertyChanged(nameof(IsRefreshSpinning));
        OnPropertyChanged(nameof(CanRefresh));
        OnPropertyChanged(nameof(RefreshButtonLabel));
    }

    public void NavigateEditorBack()
    {
        if (!CanNavigateEditorBack)
        {
            return;
        }

        _suppressEditorHistory = true;
        _editorHistoryIndex = Math.Max(0, _editorHistoryIndex - 1);
        FocusEditorTabIndex = _editorHistory[_editorHistoryIndex];
        _suppressEditorHistory = false;
        UpdateEditorHistoryNavigation();
    }

    public void NavigateEditorForward()
    {
        if (!CanNavigateEditorForward)
        {
            return;
        }

        _suppressEditorHistory = true;
        _editorHistoryIndex = Math.Min(_editorHistory.Count - 1, _editorHistoryIndex + 1);
        FocusEditorTabIndex = _editorHistory[_editorHistoryIndex];
        _suppressEditorHistory = false;
        UpdateEditorHistoryNavigation();
    }

    private void InitializeEditorHistory()
    {
        _editorHistory.Clear();
        _editorHistory.Add(FocusEditorTabIndex);
        _editorHistoryIndex = 0;
        UpdateEditorHistoryNavigation();
    }

    private void RecordEditorHistory(int tabIndex)
    {
        if (_editorHistoryIndex >= 0 && _editorHistory[_editorHistoryIndex] == tabIndex)
        {
            UpdateEditorHistoryNavigation();
            return;
        }

        if (_editorHistoryIndex < _editorHistory.Count - 1)
        {
            _editorHistory.RemoveRange(_editorHistoryIndex + 1, _editorHistory.Count - _editorHistoryIndex - 1);
        }

        _editorHistory.Add(tabIndex);
        _editorHistoryIndex = _editorHistory.Count - 1;
        UpdateEditorHistoryNavigation();
    }

    private void UpdateEditorHistoryNavigation()
    {
        CanNavigateEditorBack = _editorHistoryIndex > 0;
        CanNavigateEditorForward = _editorHistoryIndex >= 0 && _editorHistoryIndex < _editorHistory.Count - 1;
    }

    private void SetEditorTabFromSelection(int tabIndex)
    {
        if (FocusEditorTabIndex == tabIndex)
        {
            return;
        }

        FocusEditorTabIndex = tabIndex;
    }

    public void OpenStagingFromSidebar()
    {
        SetEditorTabFromSelection(ChangesTabIndex);
    }

    public void ResetGraphWidths()
    {
        GraphGraphWidth = DefaultGraphWidth;
        GraphRefsWidth = DefaultRefsWidth;
        GraphMessageWidth = DefaultMessageWidth;
        GraphMetaWidth = DefaultMetaWidth;
    }

    public void ResetGraphColumns()
    {
        _refsWidthAuto = true;
        _metaWidthAuto = true;
        GraphRefsWidth = DefaultRefsWidth;
        GraphMessageWidth = DefaultMessageWidth;
        GraphMetaWidth = DefaultMetaWidth;
        UpdateAutoGraphColumnWidths();
        _ = SaveGraphColumnSettingsAsync();
    }

    public void ResetGraphColumn(string column)
    {
        switch (column)
        {
            case "graph":
                GraphGraphWidth = DefaultGraphWidth;
                break;
            case "refs":
                _refsWidthAuto = true;
                GraphRefsWidth = DefaultRefsWidth;
                UpdateAutoGraphColumnWidths();
                break;
            case "message":
                GraphMessageWidth = DefaultMessageWidth;
                break;
            case "meta":
                _metaWidthAuto = true;
                GraphMetaWidth = DefaultMetaWidth;
                UpdateAutoGraphColumnWidths();
                break;
        }

        _ = SaveGraphColumnSettingsAsync();
    }

    public void ToggleCommitDiffFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (ExpandedCommitDiffFiles.Contains(path))
        {
            ExpandedCommitDiffFiles.Remove(path);
        }
        else
        {
            ExpandedCommitDiffFiles.Add(path);
        }
    }

    public void ExpandAllCommitDiffFiles()
    {
        ExpandedCommitDiffFiles.Clear();
        if (SelectedCommitDiff is null)
        {
            return;
        }

        foreach (var file in SelectedCommitDiff.Files)
        {
            ExpandedCommitDiffFiles.Add(file.Path);
        }
    }

    public void CollapseAllCommitDiffFiles()
    {
        ExpandedCommitDiffFiles.Clear();
    }

    public async Task CheckoutSelectedCommitAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedCommit is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.CheckoutCommitAsync(RepoPath, SelectedCommit.Hash, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task CheckoutCommitAsync(string commitHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath) || string.IsNullOrWhiteSpace(commitHash))
        {
            return;
        }

        var result = await _gitWriteService.CheckoutCommitAsync(RepoPath, commitHash, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
    }

    public async Task ResetSelectedCommitAsync(GitWriteService.ResetMode mode, CancellationToken cancellationToken = default)
    {
        if (SelectedCommit is null || string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var result = await _gitWriteService.ResetToCommitAsync(RepoPath, SelectedCommit.Hash, mode, cancellationToken);
        await HandleOperationAsync(result, cancellationToken);
        await RefreshAsync(cancellationToken);
    }

    private async Task LoadSelectedCommitDiffAsync(CommitInfo? commit)
    {
        if (string.IsNullOrWhiteSpace(RepoPath) || commit is null)
        {
            SelectedCommitDiffText = string.Empty;
            SelectedCommitDiff = null;
            ExpandedCommitDiffFiles.Clear();
            return;
        }

        var requestId = Interlocked.Increment(ref _commitDiffRequestId);
        IsLoadingCommitDiff = true;
        try
        {
            var diff = await _gitReadService.GetCommitDiffStructuredAsync(RepoPath, commit.Hash);
            if (requestId == _commitDiffRequestId)
            {
                SelectedCommitDiff = diff;
                SelectedCommitDiffText = diff?.RawText ?? string.Empty;
            try
            {
                StashErrorMessage = string.Empty;
                IsStashErrorVisible = false;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load stashes.");
                StashErrorMessage = "Failed to load stashes.";
                IsStashErrorVisible = true;
            }
            finally
            {
                ApplyStashFilters();
            }
                if (diff is not null)
                {
                    foreach (var file in diff.Files)
                    {
                        ExpandedCommitDiffFiles.Add(file.Path);
                    }
                }
            }
        }
        catch
        {
            if (requestId == _commitDiffRequestId)
            {
                SelectedCommitDiffText = string.Empty;
                SelectedCommitDiff = null;
                ExpandedCommitDiffFiles.Clear();
            }
        }
        finally
        {
            if (requestId == _commitDiffRequestId)
            {
                IsLoadingCommitDiff = false;
            }
        }
    }

    private void ApplyPullRequestFilters()
    {
        IEnumerable<PullRequestInfo> query = PullRequests;

        query = PullRequestFilter switch
        {
            PullRequestFilterOption.OpenNotDraft => query.Where(pr => !pr.IsDraft),
            PullRequestFilterOption.OpenDraft => query.Where(pr => pr.IsDraft),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(PullRequestSearch))
        {
            var search = PullRequestSearch.Trim().ToLowerInvariant();
            query = query.Where(pr =>
                pr.Title.ToLowerInvariant().Contains(search) ||
                pr.HeadRef.ToLowerInvariant().Contains(search) ||
                pr.BaseRef.ToLowerInvariant().Contains(search) ||
                pr.Author.ToLowerInvariant().Contains(search));
        }

        query = PullRequestSort switch
        {
            PullRequestSortOption.Comments => query.OrderByDescending(pr => pr.Comments),
            PullRequestSortOption.FirstCommit => query.OrderBy(pr => pr.CreatedAt),
            PullRequestSortOption.LastCommit => query.OrderByDescending(pr => pr.UpdatedAt),
            _ => query.OrderByDescending(pr => pr.UpdatedAt)
        };

        FilteredPullRequests.Clear();
        foreach (var pr in query)
        {
            FilteredPullRequests.Add(pr);
        }

        var filterParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(PullRequestSearch))
        {
            filterParts.Add($"\"{PullRequestSearch.Trim()}\"");
        }

        if (PullRequestFilter == PullRequestFilterOption.OpenDraft)
        {
            filterParts.Add("Drafts");
        }
        else if (PullRequestFilter == PullRequestFilterOption.AllOpen)
        {
            filterParts.Add("All Open");
        }

        PullRequestActiveFilter = filterParts.Count > 0 ? string.Join(" · ", filterParts) : string.Empty;
    }

    private void ApplyRepoFilters()
    {
        var search = RepoSearch.Trim();
        var hasSearch = !string.IsNullOrWhiteSpace(search);
        var lowered = hasSearch ? search.ToLowerInvariant() : string.Empty;

        FilteredOpenRepos.Clear();
        foreach (var repo in OpenRepos)
        {
            if (!hasSearch || repo.Name.ToLowerInvariant().Contains(lowered) || repo.Path.ToLowerInvariant().Contains(lowered))
            {
                FilteredOpenRepos.Add(repo);
            }
        }

        FilteredSiblingRepos.Clear();
        foreach (var repo in SiblingRepos)
        {
            if (!hasSearch || repo.Name.ToLowerInvariant().Contains(lowered) || repo.Path.ToLowerInvariant().Contains(lowered))
            {
                FilteredSiblingRepos.Add(repo);
            }
        }
    }

    private void RefreshWorktreeParentFilters()
    {
        WorktreeParentFilterOptions.Clear();
        WorktreeParentFilterOptions.Add("All");

        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            WorktreeParentFilter = "All";
            return;
        }

        foreach (var parent in GetWorktreeParents(Worktrees, RepoPath))
        {
            if (!WorktreeParentFilterOptions.Contains(parent))
            {
                WorktreeParentFilterOptions.Add(parent);
            }
        }

        if (!WorktreeParentFilterOptions.Contains(WorktreeParentFilter))
        {
            WorktreeParentFilter = "All";
        }
    }

    private void ApplyWorktreeFilters()
    {
        IEnumerable<WorktreeInfo> query = Worktrees;

        if (!string.IsNullOrWhiteSpace(RepoPath))
        {
            query = query.Where(wt => !string.Equals(wt.Path, RepoPath, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.Equals(WorktreeParentFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            var filter = WorktreeParentFilter;
            if (string.Equals(filter, "main", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(RepoPath))
            {
                query = query.Where(wt => wt.Path.StartsWith(RepoPath!, StringComparison.OrdinalIgnoreCase));
            }
            else
            {
                query = query.Where(wt => wt.Path.Contains($"/{filter}/", StringComparison.OrdinalIgnoreCase));
            }
        }

        if (!string.IsNullOrWhiteSpace(WorktreeSearch))
        {
            var search = WorktreeSearch.Trim().ToLowerInvariant();
            query = query.Where(wt =>
                wt.Path.ToLowerInvariant().Contains(search) ||
                (wt.Branch?.ToLowerInvariant().Contains(search) ?? false));
        }

        query = WorktreeSort switch
        {
            WorktreeSortOption.FolderName => query.OrderBy(wt => Path.GetFileName(wt.Path)),
            WorktreeSortOption.BranchName => query.OrderBy(wt => wt.Branch ?? Path.GetFileName(wt.Path)),
            _ => query.OrderByDescending(wt => wt.LastModified ?? DateTimeOffset.MinValue)
        };

        var filtered = query.ToList();

        if (!string.IsNullOrWhiteSpace(RepoPath))
        {
            var main = Worktrees.FirstOrDefault(wt => string.Equals(wt.Path, RepoPath, StringComparison.OrdinalIgnoreCase));
            if (main is not null)
            {
                var workingFolder = new WorktreeInfo(
                    main.Path,
                    main.Head,
                    main.Branch ?? CurrentBranchName,
                    main.ChangedFiles,
                    main.Additions,
                    main.Deletions,
                    true,
                    main.LastModified,
                    true);

                var matchesParent = string.Equals(WorktreeParentFilter, "All", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(WorktreeParentFilter, "main", StringComparison.OrdinalIgnoreCase);

                var matchesSearch = string.IsNullOrWhiteSpace(WorktreeSearch) ||
                    workingFolder.Path.ToLowerInvariant().Contains(WorktreeSearch.Trim().ToLowerInvariant()) ||
                    (workingFolder.Branch?.ToLowerInvariant().Contains(WorktreeSearch.Trim().ToLowerInvariant()) ?? false);

                if (matchesParent && matchesSearch)
                {
                    filtered.Insert(0, workingFolder);
                }
            }
        }

        FilteredWorktrees.Clear();
        foreach (var wt in filtered)
        {
            FilteredWorktrees.Add(wt);
        }

        var filterParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(WorktreeSearch))
        {
            filterParts.Add($"\"{WorktreeSearch.Trim()}\"");
        }

        if (!string.Equals(WorktreeParentFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            filterParts.Add(WorktreeParentFilter);
        }

        WorktreeActiveFilter = filterParts.Count > 0 ? string.Join(" · ", filterParts) : string.Empty;
    }

    private void ApplyStashFilters()
    {
        IEnumerable<StashInfo> query = Stashes;

        query = StashFilter switch
        {
            StashFilterOption.HasChanges => query.Where(st => !st.IsRedundant),
            StashFilterOption.Redundant => query.Where(st => st.IsRedundant),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(StashSearch))
        {
            var search = StashSearch.Trim().ToLowerInvariant();
            query = query.Where(st =>
                st.Message.ToLowerInvariant().Contains(search) ||
                st.Branch.ToLowerInvariant().Contains(search));
        }

        query = StashSort switch
        {
            StashSortOption.Message => query.OrderBy(st => st.Message),
            StashSortOption.Branch => query.OrderBy(st => st.Branch),
            _ => query.OrderByDescending(st => st.Date)
        };

        FilteredStashes.Clear();
        foreach (var stash in query)
        {
            FilteredStashes.Add(stash);
        }

        var filterParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(StashSearch))
        {
            filterParts.Add($"\"{StashSearch.Trim()}\"");
        }

        if (StashFilter == StashFilterOption.HasChanges)
        {
            filterParts.Add("Has Changes");
        }
        else if (StashFilter == StashFilterOption.Redundant)
        {
            filterParts.Add("Redundant");
        }

        StashActiveFilter = filterParts.Count > 0 ? string.Join(" · ", filterParts) : string.Empty;
    }

    private void ApplyPluginFilters()
    {
        RefreshAppPlugins();

        IEnumerable<PluginSettingsEntry> query = Plugins;

        query = PluginFilter switch
        {
            PluginFilterOption.Apps => query.Where(plugin => plugin.IsApp),
            PluginFilterOption.Panels => query.Where(plugin => plugin.IsPanel),
            PluginFilterOption.Widgets => query.Where(plugin => plugin.IsWidget),
            PluginFilterOption.Services => query.Where(plugin => plugin.IsService),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(PluginSearch))
        {
            var search = PluginSearch.Trim().ToLowerInvariant();
            query = query.Where(plugin =>
                plugin.Name.ToLowerInvariant().Contains(search) ||
                plugin.Description.ToLowerInvariant().Contains(search) ||
                plugin.Author.ToLowerInvariant().Contains(search) ||
                plugin.Id.ToLowerInvariant().Contains(search));
        }

        query = query
            .OrderBy(plugin => plugin.IconOrder)
            .ThenBy(plugin => plugin.Name, StringComparer.OrdinalIgnoreCase);

        FilteredPlugins.Clear();
        foreach (var plugin in query)
        {
            FilteredPlugins.Add(plugin);
        }

        var filterParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(PluginSearch))
        {
            filterParts.Add($"\"{PluginSearch.Trim()}\"");
        }

        if (PluginFilter != PluginFilterOption.All)
        {
            filterParts.Add(PluginFilter.ToString());
        }

        PluginActiveFilter = filterParts.Count > 0 ? string.Join(" · ", filterParts) : string.Empty;
    }

    private void RefreshAppPlugins()
    {
        var apps = Plugins
            .Where(plugin => plugin.IsApp && plugin.IsEnabled)
            .OrderBy(plugin => plugin.IconOrder)
            .ThenBy(plugin => plugin.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        AppPlugins.Clear();
        foreach (var plugin in apps)
        {
            AppPlugins.Add(plugin);
        }

        if (!string.IsNullOrWhiteSpace(ActivePluginAppId) &&
            apps.All(plugin => !string.Equals(plugin.Id, ActivePluginAppId, StringComparison.OrdinalIgnoreCase)))
        {
            ActivePluginAppId = null;
        }
    }

    private void UpdateActivePluginApp()
    {
        var app = string.IsNullOrWhiteSpace(ActivePluginAppId)
            ? null
            : Plugins.FirstOrDefault(plugin =>
                plugin.IsApp &&
                plugin.IsEnabled &&
                string.Equals(plugin.Id, ActivePluginAppId, StringComparison.OrdinalIgnoreCase));

        ActivePluginApp = app;
        foreach (var plugin in Plugins.Where(p => p.IsApp))
        {
            plugin.IsActive = app is not null && string.Equals(plugin.Id, app.Id, StringComparison.OrdinalIgnoreCase);
        }
        ActivePluginNavigation.Clear();

        if (app is null)
        {
            ActivePluginNavItemId = null;
            OnPropertyChanged(nameof(IsPluginAppActive));
            OnPropertyChanged(nameof(ShowMainCanvas));
            OnPropertyChanged(nameof(ShowEmptyState));
            return;
        }

        if (app.Navigation.Count == 0)
        {
            ActivePluginNavItemId = null;
            OnPropertyChanged(nameof(IsPluginAppActive));
            OnPropertyChanged(nameof(ShowMainCanvas));
            OnPropertyChanged(nameof(ShowEmptyState));
            return;
        }

        var activeNavId = ActivePluginNavItemId;
        if (string.IsNullOrWhiteSpace(activeNavId) ||
            app.Navigation.All(item => !string.Equals(item.Id, activeNavId, StringComparison.OrdinalIgnoreCase)))
        {
            activeNavId = app.Navigation[0].Id;
        }

        ActivePluginNavItemId = activeNavId;

        foreach (var item in app.Navigation)
        {
            ActivePluginNavigation.Add(new PluginNavItemEntry(item,
                string.Equals(item.Id, activeNavId, StringComparison.OrdinalIgnoreCase)));
        }

        OnPropertyChanged(nameof(IsPluginAppActive));
        OnPropertyChanged(nameof(ShowMainCanvas));
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    private void ApplyCommitFilters()
    {
        IEnumerable<CommitInfo> query = Commits;

        query = CommitFilter switch
        {
            CommitFilterOption.BranchHeads => query.Where(commit => commit.Refs.Count > 0),
            CommitFilterOption.Unmerged => query.Where(commit =>
                !commit.Refs.Any(r => r.Contains("main", StringComparison.OrdinalIgnoreCase) || r.Contains("master", StringComparison.OrdinalIgnoreCase))),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(CommitSearch))
        {
            var search = CommitSearch.Trim().ToLowerInvariant();
            query = query.Where(commit =>
                commit.Subject.ToLowerInvariant().Contains(search) ||
                commit.Author.ToLowerInvariant().Contains(search) ||
                commit.ShortHash.ToLowerInvariant().Contains(search));
        }

        query = CommitSort switch
        {
            CommitSortOption.Author => query.OrderBy(commit => commit.Author),
            CommitSortOption.Message => query.OrderBy(commit => commit.Subject),
            _ => query
        };

        FilteredCommits.Clear();
        foreach (var commit in query)
        {
            FilteredCommits.Add(commit);
        }

        var filterParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(CommitSearch))
        {
            filterParts.Add($"\"{CommitSearch.Trim()}\"");
        }

        if (CommitFilter == CommitFilterOption.BranchHeads)
        {
            filterParts.Add("Branch Heads");
        }
        else if (CommitFilter == CommitFilterOption.Unmerged)
        {
            filterParts.Add("Unmerged");
        }

        CommitActiveFilter = filterParts.Count > 0 ? string.Join(" · ", filterParts) : string.Empty;

        UpdateAutoGraphColumnWidths();
    }

    public void MarkGraphColumnUserResized(string column)
    {
        switch (column)
        {
            case "refs":
                _refsWidthAuto = false;
                break;
            case "meta":
                _metaWidthAuto = false;
                break;
        }
    }

    private async Task LoadGraphColumnSettingsAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        var settings = await _settingsStore.LoadAsync(cancellationToken);
        if (settings.GraphColumnSettingsByRepo is not null &&
            settings.GraphColumnSettingsByRepo.TryGetValue(RepoPath, out var graphSettings) &&
            graphSettings is not null)
        {
            _suppressGraphSettingsSave = true;

            GraphGraphWidth = ClampGraphWidth(graphSettings.GraphWidth ?? DefaultGraphWidth);
            GraphMessageWidth = ClampMessageWidth(graphSettings.MessageWidth ?? DefaultMessageWidth);

            if (graphSettings.RefsWidth.HasValue)
            {
                _refsWidthAuto = false;
                GraphRefsWidth = ClampRefsWidth(graphSettings.RefsWidth.Value);
            }
            else
            {
                _refsWidthAuto = true;
            }

            if (graphSettings.MetaWidth.HasValue)
            {
                _metaWidthAuto = false;
                GraphMetaWidth = ClampMetaWidth(graphSettings.MetaWidth.Value);
            }
            else
            {
                _metaWidthAuto = true;
            }

            _suppressGraphSettingsSave = false;
        }
        else
        {
            _refsWidthAuto = true;
            _metaWidthAuto = true;
        }

        _graphSettingsLoaded = true;
    }

    private async Task SaveGraphColumnSettingsAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(RepoPath))
        {
            return;
        }

        try
        {
            var settings = await _settingsStore.LoadAsync(cancellationToken);
            var graphSettings = new GraphColumnSettings
            {
                GraphWidth = GraphGraphWidth,
                MessageWidth = GraphMessageWidth,
                RefsWidth = _refsWidthAuto ? null : GraphRefsWidth,
                MetaWidth = _metaWidthAuto ? null : GraphMetaWidth
            };

            var updatedMap = settings.GraphColumnSettingsByRepo is null
                ? new Dictionary<string, GraphColumnSettings>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, GraphColumnSettings>(settings.GraphColumnSettingsByRepo, StringComparer.OrdinalIgnoreCase);

            updatedMap[RepoPath] = graphSettings;
            var updated = settings with { GraphColumnSettingsByRepo = updatedMap };
            await _settingsStore.SaveAsync(updated, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save graph column settings.");
        }
    }

    private async Task LoadCanvasSettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var savedCanvases = settings.Canvases?.ToList() ?? new List<CanvasConfig>();

        var merged = new List<CanvasConfig>();
        foreach (var preset in CanvasPresets.Presets)
        {
            var saved = savedCanvases.FirstOrDefault(c => string.Equals(c.Id, preset.Id, StringComparison.OrdinalIgnoreCase));
            merged.Add(saved is null ? preset : MergeCanvasPreset(preset, saved));
        }

        foreach (var custom in savedCanvases.Where(c => !c.IsPreset))
        {
            merged.Add(custom);
        }

        Canvases.Clear();
        foreach (var canvas in merged)
        {
            Canvases.Add(canvas);
        }

        _suppressCanvasSettingsSave = true;
        ActiveCanvasId = string.IsNullOrWhiteSpace(settings.ActiveCanvasId) ? "radar" : settings.ActiveCanvasId;
        ActiveCanvasIndex = CanvasIdToIndex(ActiveCanvasId);
        UpdateActiveCanvas();
        _suppressCanvasSettingsSave = false;

        _canvasSettingsLoaded = true;

        if (settings.Canvases is null)
        {
            await SaveCanvasSettingsAsync(cancellationToken);
        }
    }

    private async Task SaveCanvasSettingsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var settings = await _settingsStore.LoadAsync(cancellationToken);
            var updated = settings with
            {
                ActiveCanvasId = ActiveCanvasId,
                Canvases = Canvases.ToList()
            };

            await _settingsStore.SaveAsync(updated, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save canvas settings.");
        }
    }

    partial void OnActiveCanvasIdChanged(string value)
    {
        ActiveCanvasIndex = CanvasIdToIndex(value);
        UpdateActiveCanvas();
        OnPropertyChanged(nameof(IsSettingsActive));

        if (_suppressCanvasSettingsSave || !_canvasSettingsLoaded)
        {
            return;
        }

        _ = SaveCanvasSettingsAsync();
    }

    private static CanvasConfig MergeCanvasPreset(CanvasConfig preset, CanvasConfig saved)
    {
        var savedMap = saved.Columns.ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);
        var mergedColumns = new List<CanvasColumnConfig>();

        foreach (var column in preset.Columns)
        {
            if (savedMap.TryGetValue(column.Id, out var savedColumn))
            {
                mergedColumns.Add(column with
                {
                    Width = savedColumn.Width ?? column.Width,
                    MinWidth = savedColumn.MinWidth ?? column.MinWidth,
                    Visible = savedColumn.Visible ?? column.Visible,
                    Collapsible = savedColumn.Collapsible ?? column.Collapsible,
                    Label = savedColumn.Label ?? column.Label,
                    Icon = savedColumn.Icon ?? column.Icon,
                    Panel = string.IsNullOrWhiteSpace(savedColumn.Panel) ? column.Panel : savedColumn.Panel,
                    SlotType = string.IsNullOrWhiteSpace(savedColumn.SlotType) ? column.SlotType : savedColumn.SlotType
                });
            }
            else
            {
                mergedColumns.Add(column);
            }
        }

        return preset with
        {
            Name = string.IsNullOrWhiteSpace(saved.Name) ? preset.Name : saved.Name,
            Icon = saved.Icon ?? preset.Icon,
            Columns = mergedColumns
        };
    }

    private static int CanvasIdToIndex(string? canvasId) => canvasId switch
    {
        "focus" => 1,
        "graph" => 2,
        _ => 0
    };

    private static string IndexToCanvasId(int index) => index switch
    {
        1 => "focus",
        2 => "graph",
        _ => "radar"
    };

    private async Task LoadRecentReposAsync(CancellationToken cancellationToken)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var repos = settings.RecentRepos?.Where(r => !string.IsNullOrWhiteSpace(r)).ToList() ?? new List<string>();

        RecentRepos.Clear();
        foreach (var repo in repos.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            RecentRepos.Add(repo);
        }

        if (RecentRepos.Count > 0)
        {
            SelectedRecentRepo = RecentRepos[0];
        }
    }

    private async Task AddRecentRepoAsync(string? path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var list = RecentRepos.ToList();
        list.RemoveAll(r => string.Equals(r, path, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, path);
        if (list.Count > 12)
        {
            list = list.Take(12).ToList();
        }

        RecentRepos.Clear();
        foreach (var repo in list)
        {
            RecentRepos.Add(repo);
        }

        SelectedRecentRepo = path;

        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var updated = settings with { RecentRepos = list };
        await _settingsStore.SaveAsync(updated, cancellationToken);
    }

    public async Task SwitchToRecentRepoAsync(string? path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            StatusMessage = "Select a recent repository.";
            return;
        }

        if (IsSwitchingRepo)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(RepoPath) &&
            string.Equals(RepoPath, path, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        SwitchingRepoPath = path;
        try
        {
            RepoPath = path;
            await _repoSelectionService.SetLastRepoPathAsync(RepoPath, cancellationToken);
            await AddRecentRepoAsync(RepoPath, cancellationToken);
            await AddOpenRepoAsync(RepoPath, cancellationToken);
            StatusMessage = "Repository selected.";
            AddStatus($"Repository selected: {RepoPath}");
            _logger.LogInformation("Repository selected: {RepoPath}", RepoPath);
            await LoadGraphColumnSettingsAsync(cancellationToken);
            await LoadRepoManagerAsync(cancellationToken);
            await RefreshAsync(cancellationToken);
        }
        finally
        {
            SwitchingRepoPath = null;
        }
    }

    public async Task RemoveRecentRepoAsync(string? path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var list = RecentRepos.ToList();
        list.RemoveAll(r => string.Equals(r, path, StringComparison.OrdinalIgnoreCase));
        RecentRepos.Clear();
        foreach (var repo in list)
        {
            RecentRepos.Add(repo);
        }

        if (SelectedRecentRepo == path)
        {
            SelectedRecentRepo = RecentRepos.FirstOrDefault();
        }

        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var updated = settings with { RecentRepos = list };
        await _settingsStore.SaveAsync(updated, cancellationToken);
    }

    public async Task CloseOpenRepoAsync(RepoEntry? repo, CancellationToken cancellationToken = default)
    {
        if (repo is null || string.IsNullOrWhiteSpace(repo.Path))
        {
            return;
        }

        if (IsSwitchingRepo)
        {
            return;
        }

        var list = OpenRepos.Select(r => r.Path).ToList();
        list.RemoveAll(r => string.Equals(r, repo.Path, StringComparison.OrdinalIgnoreCase));
        await SaveOpenReposAsync(list, cancellationToken);
        await LoadRepoManagerAsync(cancellationToken);

        if (RepoPath is not null && string.Equals(RepoPath, repo.Path, StringComparison.OrdinalIgnoreCase))
        {
            var next = OpenRepos.FirstOrDefault(r => !string.Equals(r.Path, repo.Path, StringComparison.OrdinalIgnoreCase));
            if (next is not null)
            {
                await SwitchToRecentRepoAsync(next.Path, cancellationToken);
            }
            else
            {
                RepoPath = null;
                StatusMessage = "No repository selected.";
            }
        }
    }

    public async Task SwitchToRepoEntryAsync(RepoEntry? repo, CancellationToken cancellationToken = default)
    {
        if (repo is null)
        {
            return;
        }

        if (IsSwitchingRepo || repo.IsActive ||
            (!string.IsNullOrWhiteSpace(RepoPath) &&
             string.Equals(RepoPath, repo.Path, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        await SwitchToRecentRepoAsync(repo.Path, cancellationToken);
    }

    private async Task LoadRepoManagerAsync(CancellationToken cancellationToken)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var openPaths = settings.OpenRepos?.Where(r => !string.IsNullOrWhiteSpace(r)).ToList() ?? new List<string>();

        if (!string.IsNullOrWhiteSpace(RepoPath) && !openPaths.Any(r => string.Equals(r, RepoPath, StringComparison.OrdinalIgnoreCase)))
        {
            openPaths.Insert(0, RepoPath!);
        }

        OpenRepos.Clear();
        foreach (var path in openPaths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            OpenRepos.Add(BuildRepoEntry(path, isOpen: true));
        }

        SelectedOpenRepo = OpenRepos.FirstOrDefault();

        SiblingRepos.Clear();
        foreach (var sibling in GetSiblingRepos(RepoPath, openPaths))
        {
            SiblingRepos.Add(sibling);
        }

        SelectedSiblingRepo = SiblingRepos.FirstOrDefault();

        await SaveOpenReposAsync(OpenRepos.Select(r => r.Path).ToList(), cancellationToken);
    }

    private void UpdateRepoSwitchingState()
    {
        if (OpenRepos.Count == 0)
        {
            return;
        }

        var switching = SwitchingRepoPath;
        for (var i = 0; i < OpenRepos.Count; i++)
        {
            var repo = OpenRepos[i];
            var isSwitching = !string.IsNullOrWhiteSpace(switching) &&
                              string.Equals(repo.Path, switching, StringComparison.OrdinalIgnoreCase);

            if (repo.IsSwitching == isSwitching)
            {
                continue;
            }

            OpenRepos[i] = repo with { IsSwitching = isSwitching };
        }
    }

    private async Task AddOpenRepoAsync(string? path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var list = OpenRepos.Select(r => r.Path).ToList();
        list.RemoveAll(r => string.Equals(r, path, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, path);
        if (list.Count > 12)
        {
            list = list.Take(12).ToList();
        }

        await SaveOpenReposAsync(list, cancellationToken);
    }

    private async Task SaveOpenReposAsync(IReadOnlyList<string> openRepos, CancellationToken cancellationToken)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var updated = settings with { OpenRepos = openRepos.ToList() };
        await _settingsStore.SaveAsync(updated, cancellationToken);
    }

    private RepoEntry BuildRepoEntry(string path, bool isOpen)
    {
        var name = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return new RepoEntry
        {
            Path = path,
            Name = string.IsNullOrWhiteSpace(name) ? path : name,
            IsActive = !string.IsNullOrWhiteSpace(RepoPath) && string.Equals(RepoPath, path, StringComparison.OrdinalIgnoreCase),
            IsOpen = isOpen,
            IsSwitching = !string.IsNullOrWhiteSpace(SwitchingRepoPath) &&
                          string.Equals(SwitchingRepoPath, path, StringComparison.OrdinalIgnoreCase)
        };
    }

    private IEnumerable<RepoEntry> GetSiblingRepos(string? repoPath, IReadOnlyCollection<string> openRepos)
    {
        if (string.IsNullOrWhiteSpace(repoPath))
        {
            yield break;
        }

        var parent = Directory.GetParent(repoPath);
        if (parent is null || !parent.Exists)
        {
            yield break;
        }

        foreach (var dir in parent.GetDirectories())
        {
            var gitDir = Path.Combine(dir.FullName, ".git");
            if (!Directory.Exists(gitDir) && !File.Exists(gitDir))
            {
                continue;
            }

            var isOpen = openRepos.Any(r => string.Equals(r, dir.FullName, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(RepoPath) && string.Equals(RepoPath, dir.FullName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            yield return new RepoEntry
            {
                Path = dir.FullName,
                Name = dir.Name,
                IsActive = false,
                IsOpen = isOpen
            };
        }
    }

    partial void OnThemePreferenceChanged(string value)
    {
        _ = ApplyThemePreferenceAsync(value);

        if (_suppressThemeSettingsSave || !_themeSettingsLoaded)
        {
            return;
        }

        _ = SaveThemePreferenceAsync();
    }

    private async Task LoadThemeSettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        _suppressThemeSettingsSave = true;
        ThemePreference = string.IsNullOrWhiteSpace(settings.ThemePreference) ? "System" : settings.ThemePreference;
        _suppressThemeSettingsSave = false;
        await ApplyThemePreferenceAsync(ThemePreference, cancellationToken);
        _themeSettingsLoaded = true;

        if (settings.ThemePreference is null)
        {
            await SaveThemePreferenceAsync(cancellationToken);
        }
    }

    private async Task SaveThemePreferenceAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var settings = await _settingsStore.LoadAsync(cancellationToken);
            var updated = settings with { ThemePreference = ThemePreference };
            await _settingsStore.SaveAsync(updated, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save theme preference.");
        }
    }

    private async Task ApplyThemePreferenceAsync(string preference, CancellationToken cancellationToken = default)
    {
        try
        {
            await _themeService.ApplyThemeAsync(preference, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to apply theme preference.");
        }
    }

    private async Task LoadAiSettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        _aiSettings = settings.AiSettings ?? AiSettingsDefaults.Create();
        InitializeAiProviders();
        UpdateAiEncryptionStatus();
        RefreshAiUsageStats();
        if (settings.AiSettings is null)
        {
            await SaveAiSettingsAsync(cancellationToken);
        }
    }

    private void InitializeAiProviders()
    {
        if (AiProviders.Count == 0)
        {
            foreach (var definition in AiProviderDefinitions)
            {
                var entry = new AiProviderEntry(
                    definition.Id,
                    definition.Name,
                    definition.Placeholder,
                    definition.Link,
                    definition.IsFree);
                entry.PropertyChanged += OnAiProviderEntryChanged;
                AiProviders.Add(entry);
            }
        }

        UpdateAiProviderEntries();
    }

    private void UpdateAiProviderEntries()
    {
        foreach (var entry in AiProviders)
        {
            var settings = GetProviderSettings(entry.Id);
            entry.ApiKey = settings?.ApiKey ?? string.Empty;
            entry.Organization = entry.Id == AiProviderIds.OpenAi ? settings?.Organization ?? string.Empty : string.Empty;
            entry.HasKey = !string.IsNullOrWhiteSpace(settings?.ApiKey);
            entry.IsConfigured = IsProviderConfigured(entry.Id, settings);
            entry.IsDefault = string.Equals(_aiSettings.Defaults.Provider, entry.Id, StringComparison.OrdinalIgnoreCase);
            if (entry.TestStatus == AiTestStatus.Success || entry.TestStatus == AiTestStatus.Error)
            {
                entry.TestStatus = AiTestStatus.Idle;
                entry.TestMessage = string.Empty;
            }
            UpdateAiProviderActions(entry);
        }

        AiHasConfiguredProviders = AiProviders.Any(p => p.IsConfigured);
    }

    private void OnAiProviderEntryChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is not AiProviderEntry entry)
        {
            return;
        }

        if (e.PropertyName is nameof(AiProviderEntry.ApiKey) or nameof(AiProviderEntry.IsConfigured))
        {
            UpdateAiProviderActions(entry);
        }
    }

    private static void UpdateAiProviderActions(AiProviderEntry entry)
    {
        var apiKey = entry.ApiKey?.Trim() ?? string.Empty;
        var isOpenRouter = string.Equals(entry.Id, AiProviderIds.OpenRouter, StringComparison.OrdinalIgnoreCase);
        entry.ShowRemoveAction = entry.HasKey;
        entry.ShowDisableAction = isOpenRouter && entry.IsConfigured && string.IsNullOrWhiteSpace(apiKey);
        entry.PrimaryActionLabel = isOpenRouter && !entry.IsConfigured && string.IsNullOrWhiteSpace(apiKey) ? "Enable" : "Save";
        entry.CanSave = entry.IsFree || !string.IsNullOrWhiteSpace(apiKey);
    }

    private void UpdateAiEncryptionStatus()
    {
        var status = _aiService.GetEncryptionStatus();
        var backendName = AiBackendNames.TryGetValue(status.Backend, out var label)
            ? label
            : status.Backend;

        if (status.IsStrong)
        {
            AiEncryptionWarningVisible = false;
            AiEncryptionInfoVisible = true;
            AiEncryptionSummary = "Encrypted credentials";
            AiEncryptionDetail = $"API keys encrypted via {backendName}";
            return;
        }

        AiEncryptionWarningVisible = true;
        AiEncryptionInfoVisible = false;
        AiEncryptionSummary = "Weak credential encryption";
        AiEncryptionDetail = !status.Available
            ? "No system keyring available. API keys are stored with minimal protection."
            : $"Using {backendName}. Install a system keyring for stronger protection.";
    }

    private async Task SaveAiSettingsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var settings = await _settingsStore.LoadAsync(cancellationToken);
            var updated = settings with { AiSettings = _aiSettings };
            await _settingsStore.SaveAsync(updated, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save AI settings.");
        }
    }

    public async Task SaveAiProviderAsync(AiProviderEntry? entry, CancellationToken cancellationToken = default)
    {
        if (entry is null)
        {
            return;
        }

        if (entry.Id != AiProviderIds.OpenRouter && string.IsNullOrWhiteSpace(entry.ApiKey))
        {
            return;
        }

        AiSaving = true;
        try
        {
            var settings = new AiProviderSettings(entry.ApiKey.Trim(), true,
                entry.Id == AiProviderIds.OpenAi ? entry.Organization.Trim() : null);
            _aiSettings = _aiSettings with { Providers = SetProviderSettings(_aiSettings.Providers, entry.Id, settings) };
            await SaveAiSettingsAsync(cancellationToken);
            UpdateAiProviderEntries();
        }
        finally
        {
            AiSaving = false;
        }
    }

    public async Task RemoveAiProviderAsync(AiProviderEntry? entry, CancellationToken cancellationToken = default)
    {
        if (entry is null)
        {
            return;
        }

        AiSaving = true;
        try
        {
            _aiSettings = _aiSettings with { Providers = SetProviderSettings(_aiSettings.Providers, entry.Id, null) };
            await SaveAiSettingsAsync(cancellationToken);
            UpdateAiProviderEntries();
        }
        finally
        {
            AiSaving = false;
        }
    }

    public async Task DisableAiProviderAsync(AiProviderEntry? entry, CancellationToken cancellationToken = default)
    {
        if (entry is null)
        {
            return;
        }

        AiSaving = true;
        try
        {
            _aiSettings = _aiSettings with { Providers = SetProviderSettings(_aiSettings.Providers, entry.Id, new AiProviderSettings(string.Empty, false)) };
            await SaveAiSettingsAsync(cancellationToken);
            UpdateAiProviderEntries();
        }
        finally
        {
            AiSaving = false;
        }
    }

    public async Task SetDefaultAiProviderAsync(AiProviderEntry? entry, CancellationToken cancellationToken = default)
    {
        if (entry is null)
        {
            return;
        }

        AiSaving = true;
        try
        {
            _aiSettings = _aiSettings with
            {
                Defaults = _aiSettings.Defaults with
                {
                    Provider = entry.Id,
                    Models = AiSettingsDefaults.GetDefaultModels(entry.Id)
                }
            };
            await SaveAiSettingsAsync(cancellationToken);
            UpdateAiProviderEntries();
        }
        finally
        {
            AiSaving = false;
        }
    }

    public async Task TestAiProviderAsync(AiProviderEntry? entry, CancellationToken cancellationToken = default)
    {
        if (entry is null)
        {
            return;
        }

        entry.TestStatus = AiTestStatus.Testing;
        entry.TestMessage = string.Empty;

        try
        {
            var settings = GetProviderSettings(entry.Id);
            if (settings is null)
            {
                entry.TestStatus = AiTestStatus.Error;
                entry.TestMessage = "Provider not configured.";
                return;
            }

            var result = await _aiService.TestConnectionAsync(entry.Id, settings, cancellationToken);
            entry.TestStatus = result.Success ? AiTestStatus.Success : AiTestStatus.Error;
            entry.TestMessage = result.Message;
        }
        catch (Exception ex)
        {
            entry.TestStatus = AiTestStatus.Error;
            entry.TestMessage = ex.Message;
        }
    }

    public async Task ClearAiUsageHistoryAsync(CancellationToken cancellationToken = default)
    {
        if (_aiSettings.Usage is null)
        {
            return;
        }

        _aiSettings = _aiSettings with
        {
            Usage = _aiSettings.Usage with { History = new List<AiUsageRecord>() }
        };
        await SaveAiSettingsAsync(cancellationToken);
        RefreshAiUsageStats();
    }

    partial void OnAiUsageExpandedChanged(bool value)
    {
        if (value)
        {
            RefreshAiUsageStats();
        }
    }

    private void RefreshAiUsageStats()
    {
        var history = _aiSettings.Usage?.History;
        if (history is null || history.Count == 0)
        {
            AiUsageStats = new AiUsageStats(0, 0, 0, 0);
            AiUsageHasHistory = false;
            AiUsageCostDisplay = "$0.0000";
            return;
        }

        var totalCost = history.Sum(record => record.EstimatedCost);
        var totalInput = history.Sum(record => record.InputTokens);
        var totalOutput = history.Sum(record => record.OutputTokens);
        AiUsageStats = new AiUsageStats(totalCost, totalInput, totalOutput, history.Count);
        AiUsageHasHistory = history.Count > 0;
        AiUsageCostDisplay = $"${totalCost:F4}";
    }

    private AiProviderSettings? GetProviderSettings(string providerId)
    {
        return providerId.ToLowerInvariant() switch
        {
            AiProviderIds.Anthropic => _aiSettings.Providers.Anthropic,
            AiProviderIds.OpenAi => _aiSettings.Providers.OpenAi,
            AiProviderIds.Gemini => _aiSettings.Providers.Gemini,
            AiProviderIds.OpenRouter => _aiSettings.Providers.OpenRouter,
            _ => null
        };
    }

    private static AiProviders SetProviderSettings(AiProviders providers, string providerId, AiProviderSettings? settings)
    {
        return providerId.ToLowerInvariant() switch
        {
            AiProviderIds.Anthropic => providers with { Anthropic = settings },
            AiProviderIds.OpenAi => providers with { OpenAi = settings },
            AiProviderIds.Gemini => providers with { Gemini = settings },
            AiProviderIds.OpenRouter => providers with { OpenRouter = settings },
            _ => providers
        };
    }

    private static bool IsProviderConfigured(string providerId, AiProviderSettings? settings)
    {
        if (providerId == AiProviderIds.OpenRouter)
        {
            return settings?.Enabled == true;
        }

        return settings?.Enabled == true && !string.IsNullOrWhiteSpace(settings.ApiKey);
    }

    private static readonly IReadOnlyDictionary<string, string> AiBackendNames =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["keychain"] = "macOS Keychain",
            ["dpapi"] = "Windows DPAPI",
            ["gnome_libsecret"] = "GNOME Keyring",
            ["kwallet"] = "KWallet",
            ["kwallet5"] = "KWallet 5",
            ["kwallet6"] = "KWallet 6",
            ["basic_text"] = "Basic (weak)",
            ["unknown"] = "Unknown"
        };

    private static readonly IReadOnlyList<AiProviderDefinition> AiProviderDefinitions = new[]
    {
        new AiProviderDefinition(
            AiProviderIds.OpenRouter,
            "OpenRouter",
            "sk-or-... (optional for more models)",
            "https://openrouter.ai/keys",
            true),
        new AiProviderDefinition(
            AiProviderIds.Anthropic,
            "Anthropic (Claude)",
            "sk-ant-api03-...",
            "https://console.anthropic.com/settings/keys",
            false),
        new AiProviderDefinition(
            AiProviderIds.OpenAi,
            "OpenAI (GPT)",
            "sk-proj-...",
            "https://platform.openai.com/api-keys",
            false),
        new AiProviderDefinition(
            AiProviderIds.Gemini,
            "Google (Gemini)",
            "AIza...",
            "https://aistudio.google.com/app/apikey",
            false)
    };

    private sealed record AiProviderDefinition(
        string Id,
        string Name,
        string Placeholder,
        string Link,
        bool IsFree);

    private async Task LoadPluginSettingsAsync(CancellationToken cancellationToken)
    {
        await _pluginRegistryService.RegisterInstalledPluginsAsync(cancellationToken);
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var defaultEnable = settings.EnabledPlugins is null;
        var enabled = settings.EnabledPlugins is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(settings.EnabledPlugins, StringComparer.OrdinalIgnoreCase);

        _pluginGrantedPermissions.Clear();
        if (settings.GrantedPluginPermissions is not null)
        {
            foreach (var (pluginId, permissions) in settings.GrantedPluginPermissions)
            {
                if (string.IsNullOrWhiteSpace(pluginId) || permissions is null)
                {
                    continue;
                }

                var parsed = new HashSet<PluginPermission>();
                foreach (var permission in permissions)
                {
                    if (Enum.TryParse(permission, true, out PluginPermission parsedPermission))
                    {
                        parsed.Add(parsedPermission);
                    }
                }

                if (parsed.Count > 0)
                {
                    _pluginGrantedPermissions[pluginId] = parsed;
                }
            }
        }

        _pluginSettingValues.Clear();
        if (settings.PluginSettingValues is not null)
        {
            foreach (var (pluginId, values) in settings.PluginSettingValues)
            {
                if (string.IsNullOrWhiteSpace(pluginId) || values is null)
                {
                    continue;
                }

                _pluginSettingValues[pluginId] = new Dictionary<string, string>(values, StringComparer.OrdinalIgnoreCase);
            }
        }

        var installSources = settings.InstalledPlugins is null
            ? new Dictionary<string, PluginInstallSourceType>(StringComparer.OrdinalIgnoreCase)
            : settings.InstalledPlugins.ToDictionary(
                entry => entry.Manifest.Id,
                entry => entry.Source.Type,
                StringComparer.OrdinalIgnoreCase);

        Plugins.Clear();
        foreach (var manifest in _pluginHost.List())
        {
            var isEnabled = defaultEnable || enabled.Contains(manifest.Id);
            if (defaultEnable)
            {
                enabled.Add(manifest.Id);
            }

            var sourceType = installSources.TryGetValue(manifest.Id, out var source)
                ? source
                : PluginInstallSourceType.Builtin;
            var entry = new PluginSettingsEntry(manifest, isEnabled, sourceType);
            Plugins.Add(entry);
        }

        ApplyPluginFilters();
        UpdateActivePluginApp();
        PluginEmptyMessage = Plugins.Count == 0 ? "No plugins installed." : string.Empty;

        foreach (var entry in Plugins.Where(p => p.IsEnabled))
        {
            var permissions = _pluginGrantedPermissions.TryGetValue(entry.Id, out var granted)
                ? granted
                : new HashSet<PluginPermission>(entry.Permissions);

            if (!_pluginGrantedPermissions.ContainsKey(entry.Id) && permissions.Count > 0)
            {
                _pluginGrantedPermissions[entry.Id] = new HashSet<PluginPermission>(permissions);
            }

            var result = await _pluginHost.ActivateAsync(entry.Id, permissions, cancellationToken);
            if (!result.Success)
            {
                entry.IsEnabled = false;
                _logger.LogWarning("Failed to activate plugin {PluginId}: {Message}", entry.Id, result.Message);
            }
        }

        if (settings.EnabledPlugins is null || settings.GrantedPluginPermissions is null)
        {
            await SavePluginSettingsAsync(cancellationToken);
        }

        if (SelectedPlugin is not null)
        {
            var selectedId = SelectedPlugin.Id;
            SelectedPlugin = Plugins.FirstOrDefault(plugin => string.Equals(plugin.Id, selectedId, StringComparison.OrdinalIgnoreCase));
        }
    }

    private void LoadSelectedPluginConfig()
    {
        foreach (var entry in SelectedPluginSettings)
        {
            entry.PropertyChanged -= OnSelectedPluginSettingChanged;
        }

        foreach (var entry in SelectedPluginPermissions)
        {
            entry.PropertyChanged -= OnSelectedPluginPermissionChanged;
        }

        SelectedPluginSettings.Clear();
        SelectedPluginPermissions.Clear();
        PluginConfigStatus = string.Empty;
        PluginConfigStatusIsError = false;
        PluginConfigHasChanges = false;
        PluginConfigHasErrors = false;

        var plugin = SelectedPlugin;
        if (plugin is null)
        {
            return;
        }

        if (!_pluginSettingValues.TryGetValue(plugin.Id, out var values))
        {
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        foreach (var setting in plugin.Settings)
        {
            values.TryGetValue(setting.Key, out var storedValue);
            var entry = new PluginSettingEntry(setting, storedValue);
            entry.PropertyChanged += OnSelectedPluginSettingChanged;
            SelectedPluginSettings.Add(entry);
        }

        var granted = _pluginGrantedPermissions.TryGetValue(plugin.Id, out var permissions)
            ? permissions
            : new HashSet<PluginPermission>(plugin.Permissions);

        foreach (var permission in plugin.Permissions)
        {
            var entry = new PluginPermissionEntry(permission, granted.Contains(permission));
            entry.PropertyChanged += OnSelectedPluginPermissionChanged;
            SelectedPluginPermissions.Add(entry);
        }

        UpdatePluginConfigState();
    }

    private void OnSelectedPluginSettingChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PluginSettingEntry.IsDirty) or nameof(PluginSettingEntry.Error))
        {
            UpdatePluginConfigState();
        }
    }

    private void OnSelectedPluginPermissionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PluginPermissionEntry.IsGranted))
        {
            UpdatePluginConfigState();
        }
    }

    private void UpdatePluginConfigState()
    {
        var settingsChanged = SelectedPluginSettings.Any(entry => entry.IsDirty);
        var hasErrors = SelectedPluginSettings.Any(entry => !string.IsNullOrWhiteSpace(entry.Error));

        var permissionChanged = false;
        var plugin = SelectedPlugin;
        if (plugin is not null)
        {
            var granted = _pluginGrantedPermissions.TryGetValue(plugin.Id, out var permissions)
                ? permissions
                : new HashSet<PluginPermission>(plugin.Permissions);

            permissionChanged = SelectedPluginPermissions.Any(entry => entry.IsGranted != granted.Contains(entry.Permission));
        }

        PluginConfigHasChanges = settingsChanged || permissionChanged;
        PluginConfigHasErrors = hasErrors;
        OnPropertyChanged(nameof(PluginConfigCanSave));
        OnPropertyChanged(nameof(PluginConfigCanReset));
    }

    public bool PluginConfigCanSave => PluginConfigHasChanges && !PluginConfigHasErrors && !PluginConfigSaving;

    public bool PluginConfigCanReset => PluginConfigHasChanges;

    public async Task SaveSelectedPluginConfigAsync(CancellationToken cancellationToken = default)
    {
        var plugin = SelectedPlugin;
        if (plugin is null || PluginConfigSaving)
        {
            return;
        }

        if (PluginConfigHasErrors)
        {
            PluginConfigStatus = "Fix validation errors before saving.";
            PluginConfigStatusIsError = true;
            return;
        }

        PluginConfigSaving = true;
        try
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in SelectedPluginSettings)
            {
                values[entry.Key] = entry.SerializeValue();
            }

            _pluginSettingValues[plugin.Id] = values;

            var granted = SelectedPluginPermissions
                .Where(entry => entry.IsGranted)
                .Select(entry => entry.Permission)
                .ToHashSet();

            _pluginGrantedPermissions[plugin.Id] = granted;

            if (plugin.IsEnabled)
            {
                await _pluginHost.DeactivateAsync(plugin.Id, cancellationToken);
                await _pluginHost.ActivateAsync(plugin.Id, granted, cancellationToken);
            }

            await SavePluginSettingsAsync(cancellationToken);

            foreach (var entry in SelectedPluginSettings)
            {
                entry.MarkSaved();
            }

            PluginConfigStatus = "Saved.";
            PluginConfigStatusIsError = false;
            UpdatePluginConfigState();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save plugin configuration.");
            PluginConfigStatus = "Failed to save settings.";
            PluginConfigStatusIsError = true;
        }
        finally
        {
            PluginConfigSaving = false;
            OnPropertyChanged(nameof(PluginConfigCanSave));
        }
    }

    public void ResetSelectedPluginConfig()
    {
        foreach (var entry in SelectedPluginSettings)
        {
            entry.ResetToDefault();
        }

        foreach (var entry in SelectedPluginPermissions)
        {
            entry.IsGranted = true;
        }

        PluginConfigStatus = "Defaults restored.";
        PluginConfigStatusIsError = false;
        UpdatePluginConfigState();
    }

    public async Task RequestEnablePluginAsync(PluginSettingsEntry? plugin, CancellationToken cancellationToken = default)
    {
        if (plugin is null)
        {
            return;
        }

        if (plugin.Permissions.Count == 0)
        {
            await EnablePluginWithPermissionsAsync(plugin, plugin.Permissions, cancellationToken);
            return;
        }

        if (_pluginGrantedPermissions.TryGetValue(plugin.Id, out var granted) && granted.Count > 0)
        {
            await EnablePluginWithPermissionsAsync(plugin, granted, cancellationToken);
            return;
        }

        PendingPermissionPlugin = plugin;
        PendingPluginPermissions.Clear();
        foreach (var permission in plugin.Permissions)
        {
            PendingPluginPermissions.Add(new PluginPermissionEntry(permission));
        }

        PluginPermissionDialogOpen = true;
    }

    public async Task DisablePluginAsync(PluginSettingsEntry? plugin, CancellationToken cancellationToken = default)
    {
        if (plugin is null)
        {
            return;
        }

        var result = await _pluginHost.DeactivateAsync(plugin.Id, cancellationToken);
        StatusMessage = result.Message;
        AddStatus(result.Message);

        if (result.Success)
        {
            plugin.IsEnabled = false;
            ClosePluginPanels(plugin.Id);
            if (string.Equals(ActivePluginAppId, plugin.Id, StringComparison.OrdinalIgnoreCase))
            {
                ActivePluginAppId = null;
            }
            RefreshAppPlugins();
            UpdateActivePluginApp();
            await SavePluginSettingsAsync(cancellationToken);
        }
    }

    public async Task ApprovePluginPermissionsAsync(CancellationToken cancellationToken = default)
    {
        var plugin = PendingPermissionPlugin;
        if (plugin is null)
        {
            return;
        }

        var approved = PendingPluginPermissions
            .Where(entry => entry.IsGranted)
            .Select(entry => entry.Permission)
            .ToList();

        PluginPermissionDialogOpen = false;
        PendingPermissionPlugin = null;
        PendingPluginPermissions.Clear();

        await EnablePluginWithPermissionsAsync(plugin, approved, cancellationToken);
    }

    public void CancelPluginPermissions()
    {
        PluginPermissionDialogOpen = false;
        PendingPermissionPlugin = null;
        PendingPluginPermissions.Clear();
    }

    private async Task EnablePluginWithPermissionsAsync(
        PluginSettingsEntry plugin,
        IEnumerable<PluginPermission> permissions,
        CancellationToken cancellationToken)
    {
        var permissionList = permissions.ToList();
        var result = await _pluginHost.ActivateAsync(plugin.Id, permissionList, cancellationToken);
        StatusMessage = result.Message;
        AddStatus(result.Message);

        if (result.Success)
        {
            plugin.IsEnabled = true;
            _pluginGrantedPermissions[plugin.Id] = new HashSet<PluginPermission>(permissionList);
            RefreshAppPlugins();
            UpdateActivePluginApp();
            await SavePluginSettingsAsync(cancellationToken);
        }
        else
        {
            plugin.IsEnabled = false;
        }
    }

    private async Task SavePluginSettingsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var settings = await _settingsStore.LoadAsync(cancellationToken);
            var enabled = Plugins.Where(p => p.IsEnabled).Select(p => p.Id).ToList();
            var granted = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var (pluginId, permissions) in _pluginGrantedPermissions)
            {
                granted[pluginId] = permissions.Select(p => p.ToString()).ToList();
            }

            var settingValues = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var (pluginId, values) in _pluginSettingValues)
            {
                settingValues[pluginId] = new Dictionary<string, string>(values, StringComparer.OrdinalIgnoreCase);
            }

            var updated = settings with
            {
                EnabledPlugins = enabled,
                GrantedPluginPermissions = granted,
                PluginSettingValues = settingValues
            };
            await _settingsStore.SaveAsync(updated, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save plugin settings.");
        }
    }

    public void OpenPluginPanel(PluginSettingsEntry? plugin, object? data = null)
    {
        if (plugin is null || !plugin.IsPanel)
        {
            return;
        }

        if (!plugin.PanelAllowMultiple &&
            OpenPluginPanels.Any(panel => string.Equals(panel.Plugin.Id, plugin.Id, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var instanceId = $"{plugin.Id}-{Guid.NewGuid():N}";
        OpenPluginPanels.Add(new PluginPanelInstance(instanceId, plugin, data));
    }

    public void ClosePluginPanel(string instanceId)
    {
        var panel = OpenPluginPanels.FirstOrDefault(p => string.Equals(p.InstanceId, instanceId, StringComparison.OrdinalIgnoreCase));
        if (panel is not null)
        {
            OpenPluginPanels.Remove(panel);
        }
    }

    private void ClosePluginPanels(string pluginId)
    {
        for (var index = OpenPluginPanels.Count - 1; index >= 0; index--)
        {
            if (string.Equals(OpenPluginPanels[index].Plugin.Id, pluginId, StringComparison.OrdinalIgnoreCase))
            {
                OpenPluginPanels.RemoveAt(index);
            }
        }
    }

    public IReadOnlyList<PluginSettingsEntry> GetWidgetPlugins(string slot)
    {
        if (string.IsNullOrWhiteSpace(slot))
        {
            return Array.Empty<PluginSettingsEntry>();
        }

        return Plugins
            .Where(plugin => plugin.IsWidget &&
                             plugin.IsEnabled &&
                             plugin.WidgetSlots.Any(s => string.Equals(s, slot, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(plugin => plugin.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task InstallPluginAsync(CancellationToken cancellationToken = default)
    {
        if (PluginInstallBusy)
        {
            return;
        }

        var input = PluginInstallInput?.Trim();
        if (string.IsNullOrWhiteSpace(input))
        {
            PluginInstallError = "Enter a plugin source to install.";
            return;
        }

        var existingPlugins = new HashSet<string>(Plugins.Select(plugin => plugin.Id), StringComparer.OrdinalIgnoreCase);
        PluginInstallBusy = true;
        PluginInstallError = string.Empty;
        try
        {
            var source = BuildPluginInstallSource(PluginInstallSource, input);
            if (source is null)
            {
                PluginInstallError = "Unsupported plugin source.";
                return;
            }

            var result = await _pluginRegistryService.InstallAsync(source, cancellationToken);
            if (!result.Success)
            {
                PluginInstallError = result.Message;
                return;
            }

            PluginInstallDialogOpen = false;
            PluginInstallInput = string.Empty;
            await LoadPluginSettingsAsync(cancellationToken);

            var installed = Plugins.FirstOrDefault(plugin => !existingPlugins.Contains(plugin.Id));
            if (installed is not null)
            {
                await RequestEnablePluginAsync(installed, cancellationToken);
            }
        }
        finally
        {
            PluginInstallBusy = false;
        }
    }

    public async Task UninstallPluginAsync(PluginSettingsEntry? plugin, CancellationToken cancellationToken = default)
    {
        if (plugin is null || plugin.IsBuiltin || PluginInstallBusy)
        {
            return;
        }

        PluginInstallBusy = true;
        PluginInstallError = string.Empty;
        try
        {
            var result = await _pluginRegistryService.UninstallAsync(plugin.Id, cancellationToken);
            if (!result.Success)
            {
                PluginInstallError = result.Message;
                AddStatus(result.Message);
                return;
            }

            if (string.Equals(ActivePluginAppId, plugin.Id, StringComparison.OrdinalIgnoreCase))
            {
                ActivePluginAppId = null;
            }

            ClosePluginPanels(plugin.Id);
            _pluginSettingValues.Remove(plugin.Id);
            _pluginGrantedPermissions.Remove(plugin.Id);

            if (SelectedPlugin?.Id == plugin.Id)
            {
                SelectedPlugin = null;
            }

            await LoadPluginSettingsAsync(cancellationToken);
            await SavePluginSettingsAsync(cancellationToken);
            AddStatus("Plugin uninstalled.");
        }
        finally
        {
            PluginInstallBusy = false;
        }
    }

    private static PluginInstallSource? BuildPluginInstallSource(string sourceType, string input)
    {
        return sourceType.ToLowerInvariant() switch
        {
            "github" => new PluginInstallSource(PluginInstallSourceType.Github, input),
            "url" => new PluginInstallSource(PluginInstallSourceType.Url, input),
            "npm" => new PluginInstallSource(PluginInstallSourceType.Npm, input),
            _ => null
        };
    }

    public void UpdateCanvasName(string canvasId, string? name)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas => canvas with { Name = name.Trim() });
    }

    public void UpdateCanvasIcon(string canvasId, string? icon)
    {
        if (string.IsNullOrWhiteSpace(canvasId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas => canvas with { Icon = string.IsNullOrWhiteSpace(icon) ? canvas.Icon : icon.Trim() });
    }

    public void AddCanvas()
    {
        var id = $"custom-{Guid.NewGuid():N}";
        var canvas = new CanvasConfig
        {
            Id = id,
            Name = "Custom Canvas",
            Icon = "□",
            IsPreset = false,
            Columns = new List<CanvasColumnConfig>
            {
                new()
                {
                    Id = $"{id}-list",
                    SlotType = "list",
                    Panel = "branch-list",
                    Width = null,
                    MinWidth = 200,
                    Label = "List",
                    Icon = "☰",
                    Visible = true,
                    Collapsible = true
                },
                new()
                {
                    Id = $"{id}-viz",
                    SlotType = "viz",
                    Panel = "git-graph",
                    Width = null,
                    MinWidth = 320,
                    Label = "Viz",
                    Icon = "◉",
                    Visible = true,
                    Collapsible = true
                }
            }
        };

        Canvases.Add(canvas);
        UpdateActiveCanvas();
        _ = SaveCanvasSettingsAsync();
    }

    public void RemoveCanvas(string canvasId)
    {
        if (string.IsNullOrWhiteSpace(canvasId))
        {
            return;
        }

        var canvas = Canvases.FirstOrDefault(c => string.Equals(c.Id, canvasId, StringComparison.OrdinalIgnoreCase));
        if (canvas is null || canvas.IsPreset)
        {
            return;
        }

        Canvases.Remove(canvas);

        if (string.Equals(ActiveCanvasId, canvasId, StringComparison.OrdinalIgnoreCase))
        {
            ActiveCanvasId = "radar";
            ActiveCanvasIndex = CanvasIdToIndex(ActiveCanvasId);
        }

        UpdateActiveCanvas();
        _ = SaveCanvasSettingsAsync();
    }

    public void MoveCanvas(string canvasId, int direction)
    {
        if (string.IsNullOrWhiteSpace(canvasId))
        {
            return;
        }

        var list = Canvases.ToList();
        var index = list.FindIndex(c => string.Equals(c.Id, canvasId, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return;
        }

        var next = index + direction;
        if (next < 0 || next >= list.Count)
        {
            return;
        }

        (list[index], list[next]) = (list[next], list[index]);

        Canvases.Clear();
        foreach (var canvas in list)
        {
            Canvases.Add(canvas);
        }

        UpdateActiveCanvas();
        _ = SaveCanvasSettingsAsync();
    }

    public void AddCanvasColumn(string canvasId)
    {
        if (string.IsNullOrWhiteSpace(canvasId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.ToList();
            var id = $"col-{Guid.NewGuid():N}";
            columns.Add(new CanvasColumnConfig
            {
                Id = id,
                SlotType = "list",
                Panel = "branch-list",
                Width = null,
                MinWidth = 180,
                Label = "New Column",
                Icon = "☰",
                Visible = true,
                Collapsible = true
            });

            return canvas with { Columns = columns };
        });
    }

    public void RemoveCanvasColumn(string canvasId, string columnId)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.Where(c => !string.Equals(c.Id, columnId, StringComparison.OrdinalIgnoreCase)).ToList();
            return canvas with { Columns = columns };
        });
    }

    public void MoveCanvasColumn(string canvasId, string columnId, int direction)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.ToList();
            var index = columns.FindIndex(c => string.Equals(c.Id, columnId, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                return canvas;
            }

            var next = index + direction;
            if (next < 0 || next >= columns.Count)
            {
                return canvas;
            }

            (columns[index], columns[next]) = (columns[next], columns[index]);
            return canvas with { Columns = columns };
        });
    }

    public void ToggleCanvasColumnVisibility(string canvasId, string columnId)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.Select(column =>
            {
                if (!string.Equals(column.Id, columnId, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }

                var visible = column.Visible ?? true;
                return column with { Visible = !visible };
            }).ToList();

            return canvas with { Columns = columns };
        });
    }

    public void UpdateCanvasColumnSlotType(string canvasId, string columnId, string? slotType)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId) || string.IsNullOrWhiteSpace(slotType))
        {
            return;
        }

        var normalized = slotType.Trim().ToLowerInvariant();
        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.Select(column =>
            {
                if (!string.Equals(column.Id, columnId, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }

                var panel = normalized switch
                {
                    "viz" => "git-graph",
                    "editor" => "editor",
                    _ => "branch-list"
                };

                return column with { SlotType = normalized, Panel = panel };
            }).ToList();

            return canvas with { Columns = columns };
        });
    }

    public void UpdateCanvasColumnPanel(string canvasId, string columnId, string? panel)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId) || string.IsNullOrWhiteSpace(panel))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.Select(column =>
            {
                if (!string.Equals(column.Id, columnId, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }

                return column with { Panel = panel.Trim() };
            }).ToList();

            return canvas with { Columns = columns };
        });
    }

    public void UpdateCanvasColumnLabel(string canvasId, string columnId, string? label)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.Select(column =>
            {
                if (!string.Equals(column.Id, columnId, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }

                return column with { Label = string.IsNullOrWhiteSpace(label) ? column.Label : label.Trim() };
            }).ToList();

            return canvas with { Columns = columns };
        });
    }

    public void UpdateCanvasColumnIcon(string canvasId, string columnId, string? icon)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.Select(column =>
            {
                if (!string.Equals(column.Id, columnId, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }

                return column with { Icon = string.IsNullOrWhiteSpace(icon) ? column.Icon : icon.Trim() };
            }).ToList();

            return canvas with { Columns = columns };
        });
    }

    public void UpdateCanvasColumnWidth(string canvasId, string columnId, double? width)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.Select(column =>
            {
                if (!string.Equals(column.Id, columnId, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }

                return column with { Width = width };
            }).ToList();

            return canvas with { Columns = columns };
        });
    }

    public void UpdateCanvasColumnMinWidth(string canvasId, string columnId, double? minWidth)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.Select(column =>
            {
                if (!string.Equals(column.Id, columnId, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }

                return column with { MinWidth = minWidth };
            }).ToList();

            return canvas with { Columns = columns };
        });
    }

    public void ResizeCanvasColumn(string columnId, double delta)
    {
        if (ActiveCanvas is null || string.IsNullOrWhiteSpace(columnId))
        {
            return;
        }

        var column = ActiveCanvas.Columns.FirstOrDefault(c => string.Equals(c.Id, columnId, StringComparison.OrdinalIgnoreCase));
        if (column is null)
        {
            return;
        }

        var minWidth = column.MinWidth ?? 160;
        var current = column.Width ?? minWidth;
        var next = Math.Max(minWidth, current + delta);
        UpdateCanvasColumnWidth(ActiveCanvas.Id, columnId, next);
    }

    public void ReorderActiveCanvasColumn(string sourceId, string targetId)
    {
        if (ActiveCanvas is null || string.IsNullOrWhiteSpace(sourceId) || string.IsNullOrWhiteSpace(targetId))
        {
            return;
        }

        ReplaceCanvas(ActiveCanvas.Id, canvas =>
        {
            var columns = canvas.Columns.ToList();
            var sourceIndex = columns.FindIndex(c => string.Equals(c.Id, sourceId, StringComparison.OrdinalIgnoreCase));
            var targetIndex = columns.FindIndex(c => string.Equals(c.Id, targetId, StringComparison.OrdinalIgnoreCase));
            if (sourceIndex < 0 || targetIndex < 0 || sourceIndex == targetIndex)
            {
                return canvas;
            }

            var column = columns[sourceIndex];
            columns.RemoveAt(sourceIndex);
            if (targetIndex > columns.Count)
            {
                targetIndex = columns.Count;
            }

            columns.Insert(targetIndex, column);
            return canvas with { Columns = columns };
        });
    }

    public void UpdateCanvasColumnCollapsible(string canvasId, string columnId)
    {
        if (string.IsNullOrWhiteSpace(canvasId) || string.IsNullOrWhiteSpace(columnId))
        {
            return;
        }

        ReplaceCanvas(canvasId, canvas =>
        {
            var columns = canvas.Columns.Select(column =>
            {
                if (!string.Equals(column.Id, columnId, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }

                var collapsible = column.Collapsible ?? true;
                return column with { Collapsible = !collapsible };
            }).ToList();

            return canvas with { Columns = columns };
        });
    }

    private void ReplaceCanvas(string canvasId, Func<CanvasConfig, CanvasConfig> update)
    {
        if (string.IsNullOrWhiteSpace(canvasId))
        {
            return;
        }

        var index = Canvases.ToList().FindIndex(c => string.Equals(c.Id, canvasId, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return;
        }

        var updatedCanvas = update(Canvases[index]);
        Canvases[index] = updatedCanvas;
        UpdateActiveCanvas();
        _ = SaveCanvasSettingsAsync();
    }

    private void UpdateActiveCanvas()
    {
        ActiveCanvas = Canvases.FirstOrDefault(c => string.Equals(c.Id, ActiveCanvasId, StringComparison.OrdinalIgnoreCase))
            ?? Canvases.FirstOrDefault();
    }

    private void UpdateAutoGraphColumnWidths()
    {
        if (!_graphSettingsLoaded)
        {
            return;
        }

        _suppressGraphSettingsSave = true;

        if (_refsWidthAuto)
        {
            GraphRefsWidth = ClampRefsWidth(CalculateRefsAutoWidth());
        }

        if (_metaWidthAuto)
        {
            GraphMetaWidth = ClampMetaWidth(CalculateMetaAutoWidth());
        }

        _suppressGraphSettingsSave = false;
    }

    private double CalculateRefsAutoWidth()
    {
        var maxLength = 0;
        foreach (var commit in FilteredCommits)
        {
            foreach (var reference in commit.Refs)
            {
                var cleaned = CleanRef(reference);
                if (cleaned.Length > maxLength)
                {
                    maxLength = cleaned.Length;
                }
            }
        }

        if (maxLength == 0)
        {
            return DefaultRefsWidth;
        }

        return 40 + (maxLength * 7);
    }

    private double CalculateMetaAutoWidth()
    {
        var maxLength = 0;
        foreach (var commit in FilteredCommits)
        {
            var text = $"{commit.ShortHash} {commit.Author} {FormatRelativeTime(commit.Date)}";
            if (text.Length > maxLength)
            {
                maxLength = text.Length;
            }
        }

        if (maxLength == 0)
        {
            return DefaultMetaWidth;
        }

        return 32 + (maxLength * 7);
    }

    private static string CleanRef(string reference)
    {
        var cleaned = reference.Replace("HEAD -> ", string.Empty, StringComparison.OrdinalIgnoreCase);
        if (cleaned.StartsWith("origin/", StringComparison.OrdinalIgnoreCase))
        {
            cleaned = cleaned.Substring("origin/".Length);
        }

        return cleaned;
    }

    private static string FormatRelativeTime(DateTimeOffset date)
    {
        var now = DateTimeOffset.Now;
        var span = now - date;
        if (span.TotalSeconds < 0)
        {
            span = TimeSpan.Zero;
        }

        if (span.TotalMinutes < 1)
        {
            return "just now";
        }

        if (span.TotalHours < 1)
        {
            return $"{(int)span.TotalMinutes}m ago";
        }

        if (span.TotalDays < 1)
        {
            return $"{(int)span.TotalHours}h ago";
        }

        if (span.TotalDays < 30)
        {
            return $"{(int)span.TotalDays}d ago";
        }

        if (span.TotalDays < 365)
        {
            return $"{(int)(span.TotalDays / 30)}mo ago";
        }

        return $"{(int)(span.TotalDays / 365)}y ago";
    }

    private static double ClampGraphWidth(double value) => Math.Clamp(value, 40, 200);
    private static double ClampRefsWidth(double value) => Math.Clamp(value, 80, 260);
    private static double ClampMessageWidth(double value) => Math.Clamp(value, 180, 600);
    private static double ClampMetaWidth(double value) => Math.Clamp(value, 140, 320);

    private static IReadOnlyList<string> GetWorktreeParents(IEnumerable<WorktreeInfo> worktrees, string repoPath)
    {
        var parents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var wt in worktrees)
        {
            var parts = wt.Path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                if (part.StartsWith('.') &&
                    new[] { "cursor", "claude", "gemini", "junie" }.Any(a => part.Contains(a, StringComparison.OrdinalIgnoreCase)))
                {
                    parents.Add(part);
                    break;
                }

                if (part.Equals("conductor", StringComparison.OrdinalIgnoreCase) &&
                    i + 1 < parts.Length && parts[i + 1].Equals("workspaces", StringComparison.OrdinalIgnoreCase))
                {
                    parents.Add("conductor");
                    break;
                }
            }

            if (wt.Path.StartsWith(repoPath, StringComparison.OrdinalIgnoreCase))
            {
                parents.Add("main");
            }
        }

        return parents.OrderBy(p => p).ToArray();
    }


    public enum BranchFilterOption
    {
        All,
        LocalOnly,
        Unmerged
    }

    public enum BranchSortOption
    {
        Name,
        LastCommit,
        FirstCommit,
        MostCommits
    }

    public enum PullRequestFilterOption
    {
        AllOpen,
        OpenNotDraft,
        OpenDraft
    }

    public enum PullRequestSortOption
    {
        Updated,
        Comments,
        FirstCommit,
        LastCommit
    }

    public enum PluginFilterOption
    {
        All,
        Apps,
        Panels,
        Widgets,
        Services
    }

    public enum WorktreeSortOption
    {
        LastModified,
        FolderName,
        BranchName
    }

    public enum StashSortOption
    {
        Date,
        Message,
        Branch
    }

    public enum StashFilterOption
    {
        All,
        HasChanges,
        Redundant
    }

    public enum CommitFilterOption
    {
        All,
        BranchHeads,
        Unmerged
    }

    public enum CommitSortOption
    {
        Date,
        Author,
        Message
    }
}
