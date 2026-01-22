using System.Text.RegularExpressions;

namespace Ledger.Infrastructure;

public static class UrlValidator
{
    private static readonly Regex GitUrlPattern = new(
        "^(https://|git@)([\\w.-]+)(/|:)([\\w./-]+)(\\.git)?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static bool IsSafeGitUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return GitUrlPattern.IsMatch(url);
    }
}
