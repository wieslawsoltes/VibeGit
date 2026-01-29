using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ledger.App.Models;
using Ledger.App.Plugins;
using Ledger.App.ViewModels;

namespace Ledger.App.Controls;

public partial class PluginPanelHost : UserControl
{
    public static readonly StyledProperty<PluginPanelInstance?> PanelProperty =
        AvaloniaProperty.Register<PluginPanelHost, PluginPanelInstance?>(nameof(Panel));

    public static readonly StyledProperty<MainWindowViewModel?> ViewModelProperty =
        AvaloniaProperty.Register<PluginPanelHost, MainWindowViewModel?>(nameof(ViewModel));

    private Control? _cachedContent;
    private string? _cachedComponent;

    public PluginPanelHost()
    {
        InitializeComponent();
    }

    public PluginPanelInstance? Panel
    {
        get => GetValue(PanelProperty);
        set => SetValue(PanelProperty, value);
    }

    public MainWindowViewModel? ViewModel
    {
        get => GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == PanelProperty || change.Property == ViewModelProperty)
        {
            UpdateContent();
        }
    }

    private void UpdateContent()
    {
        if (Panel is null || ViewModel is null)
        {
            ContentHost.Content = null;
            _cachedContent = null;
            _cachedComponent = null;
            return;
        }

        var componentId = Panel.Plugin.Component;
        var context = new PluginComponentContext(ViewModel, Panel.Plugin, Data: Panel.Data);

        if (!string.IsNullOrWhiteSpace(componentId) &&
            _cachedContent is not null &&
            string.Equals(componentId, _cachedComponent, StringComparison.OrdinalIgnoreCase))
        {
            _cachedContent.DataContext = context;
            ContentHost.Content = _cachedContent;
            return;
        }

        _cachedComponent = componentId;
        _cachedContent = PluginComponentRegistry.Create(componentId, context) ?? BuildMissingComponent();
        ContentHost.Content = _cachedContent;
    }

    private Control BuildMissingComponent()
    {
        return new StackPanel
        {
            Spacing = 6,
            Children =
            {
                new TextBlock { Text = "Panel component not found.", FontSize = 10, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                new TextBlock { Text = Panel?.Plugin.Description ?? "Reinstall the plugin to restore the UI.", FontSize = 9 }
            }
        };
    }
}
