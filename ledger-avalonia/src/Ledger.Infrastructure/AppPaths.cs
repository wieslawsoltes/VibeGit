namespace Ledger.Infrastructure;

public sealed class AppPaths
{
    public AppPaths()
    {
        var basePath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        SettingsDirectory = Path.Combine(basePath, "LedgerAvalonia");
        SettingsFilePath = Path.Combine(SettingsDirectory, "settings.json");
    }

    public string SettingsDirectory { get; }
    public string SettingsFilePath { get; }
}
