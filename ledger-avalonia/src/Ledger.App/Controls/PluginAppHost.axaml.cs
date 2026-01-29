using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ledger.App.Models;
using Ledger.App.Plugins;
using Ledger.App.ViewModels;

namespace Ledger.App.Controls;

public partial class PluginAppHost : UserControl
{
    public static readonly StyledProperty<PluginSettingsEntry?> PluginProperty =
        AvaloniaProperty.Register<PluginAppHost, PluginSettingsEntry?>(nameof(Plugin));

    public static readonly StyledProperty<MainWindowViewModel?> ViewModelProperty =
        AvaloniaProperty.Register<PluginAppHost, MainWindowViewModel?>(nameof(ViewModel));

    public static readonly StyledProperty<string?> ActiveNavItemProperty =
        AvaloniaProperty.Register<PluginAppHost, string?>(nameof(ActiveNavItem));

    private Control? _cachedContent;
    private string? _cachedComponent;

    public PluginAppHost()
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

    public string? ActiveNavItem
    {
        get => GetValue(ActiveNavItemProperty);
        set => SetValue(ActiveNavItemProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == PluginProperty ||
            change.Property == ViewModelProperty ||
            change.Property == ActiveNavItemProperty)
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
        var context = new PluginComponentContext(ViewModel, Plugin, ActiveNavItem);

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
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Children =
            {
                new TextBlock { Text = "Component not found.", FontSize = 11, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                new TextBlock
                {
                    Text = Plugin?.Description ?? "This plugin needs to be reinstalled.",
                    FontSize = 10,
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
                }
            }
        };
    }
}
