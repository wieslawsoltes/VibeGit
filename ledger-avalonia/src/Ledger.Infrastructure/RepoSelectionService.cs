using Ledger.Core;
using Microsoft.Extensions.Logging;

namespace Ledger.Infrastructure;

public sealed class RepoSelectionService : IRepoSelectionService
{
    private readonly ISettingsStore _settingsStore;
    private readonly ILogger<RepoSelectionService> _logger;

    public RepoSelectionService(ISettingsStore settingsStore, ILogger<RepoSelectionService> logger)
    {
        _settingsStore = settingsStore;
        _logger = logger;
    }

    public async Task<string?> GetLastRepoPathAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        return settings.LastRepoPath;
    }

    public async Task SetLastRepoPathAsync(string? path, CancellationToken cancellationToken = default)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var updated = settings with { LastRepoPath = path };
        await _settingsStore.SaveAsync(updated, cancellationToken);
        _logger.LogInformation("Persisted last repository path.");
    }
}
