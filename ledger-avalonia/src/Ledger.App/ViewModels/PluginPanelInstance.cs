namespace Ledger.App.ViewModels;

public sealed record PluginPanelInstance(
    string InstanceId,
    PluginSettingsEntry Plugin,
    object? Data);
