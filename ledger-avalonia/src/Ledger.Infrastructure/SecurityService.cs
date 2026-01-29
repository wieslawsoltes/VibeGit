using Ledger.Infrastructure;

namespace Ledger.Infrastructure;

public sealed class SecurityService
{
    public bool ValidatePath(string path) => PathValidator.IsSafeAbsolutePath(path);

    public bool ValidateGitUrl(string url) => UrlValidator.IsSafeGitUrl(url);
}
