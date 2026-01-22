namespace Ledger.Infrastructure;

public static class PathValidator
{
    public static bool IsSafeAbsolutePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        if (!Path.IsPathRooted(path))
        {
            return false;
        }

        var normalized = Path.GetFullPath(path);
        return normalized == path && !normalized.Contains("..", StringComparison.Ordinal);
    }
}
