using Ledger.Infrastructure;

namespace Ledger.Services;

public sealed class SecurityService
{
    public bool ValidatePath(string path) => PathValidator.IsSafeAbsolutePath(path);

    public bool ValidateGitUrl(string url) => UrlValidator.IsSafeGitUrl(url);
}
