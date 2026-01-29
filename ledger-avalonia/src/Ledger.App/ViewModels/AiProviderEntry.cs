using CommunityToolkit.Mvvm.ComponentModel;

namespace Ledger.App.ViewModels;

public enum AiTestStatus
{
    Idle,
    Testing,
    Success,
    Error
}

public partial class AiProviderEntry : ObservableObject
{
    public AiProviderEntry(string id, string name, string placeholder, string link, bool isFree)
    {
        Id = id;
        Name = name;
        Placeholder = placeholder;
        Link = link;
        IsFree = isFree;
    }

    public string Id { get; }
    public string Name { get; }
    public string Placeholder { get; }
    public string Link { get; }
    public bool IsFree { get; }

    [ObservableProperty]
    private string _apiKey = string.Empty;

    [ObservableProperty]
    private string _organization = string.Empty;

    [ObservableProperty]
    private bool _isConfigured;

    [ObservableProperty]
    private bool _hasKey;

    [ObservableProperty]
    private bool _isDefault;

    [ObservableProperty]
    private bool _isExpanded;

    [ObservableProperty]
    private AiTestStatus _testStatus = AiTestStatus.Idle;

    [ObservableProperty]
    private string _testMessage = string.Empty;

    [ObservableProperty]
    private string _primaryActionLabel = "Save";

    [ObservableProperty]
    private bool _showRemoveAction;

    [ObservableProperty]
    private bool _showDisableAction;

    [ObservableProperty]
    private bool _canSave = true;
}
