namespace Ledger.Core;

public interface IRepoSelectionService
{
    Task<string?> GetLastRepoPathAsync(CancellationToken cancellationToken = default);
    Task SetLastRepoPathAsync(string? path, CancellationToken cancellationToken = default);
}
