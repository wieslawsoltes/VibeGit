using Ledger.App.ViewModels;

namespace Ledger.App.Models;

public sealed record PluginComponentContext(
    MainWindowViewModel ViewModel,
    PluginSettingsEntry Plugin,
    string? ActiveNavItem = null,
    object? Data = null);
