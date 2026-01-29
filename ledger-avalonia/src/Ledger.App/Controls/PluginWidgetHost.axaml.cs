using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ledger.App.Models;
using Ledger.App.Plugins;
using Ledger.App.ViewModels;

namespace Ledger.App.Controls;

public partial class PluginWidgetHost : UserControl
{
    public static readonly StyledProperty<PluginSettingsEntry?> PluginProperty =
        AvaloniaProperty.Register<PluginWidgetHost, PluginSettingsEntry?>(nameof(Plugin));

    public static readonly StyledProperty<MainWindowViewModel?> ViewModelProperty =
        AvaloniaProperty.Register<PluginWidgetHost, MainWindowViewModel?>(nameof(ViewModel));

    public static readonly StyledProperty<object?> ContextProperty =
        AvaloniaProperty.Register<PluginWidgetHost, object?>(nameof(Context));

    private Control? _cachedContent;
    private string? _cachedComponent;

    public PluginWidgetHost()
    {
        InitializeComponent();
    }

    public PluginSettingsEntry? Plugin
    {
        get => GetValue(PluginProperty);
        set => SetValue(PluginProperty, value);
    }

    public MainWindowViewModel? ViewModel
    {
        get => GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    public object? Context
    {
        get => GetValue(ContextProperty);
        set => SetValue(ContextProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == PluginProperty ||
            change.Property == ViewModelProperty ||
            change.Property == ContextProperty)
        {
            UpdateContent();
        }
    }

    private void UpdateContent()
    {
        if (Plugin is null || ViewModel is null)
        {
            ContentHost.Content = null;
            _cachedContent = null;
            _cachedComponent = null;
            return;
        }

        var componentId = Plugin.Component;
        var context = new PluginComponentContext(ViewModel, Plugin, Data: Context);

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
        return new TextBlock { Text = Plugin?.Name ?? "Widget", FontSize = 9 };
    }
}
