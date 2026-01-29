using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ledger.App.ViewModels;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace Ledger.App.Controls;

public partial class PluginWidgetSlot : UserControl
{
    public static readonly StyledProperty<string> SlotProperty =
        AvaloniaProperty.Register<PluginWidgetSlot, string>(nameof(Slot), string.Empty);

    public static readonly StyledProperty<MainWindowViewModel?> ViewModelProperty =
        AvaloniaProperty.Register<PluginWidgetSlot, MainWindowViewModel?>(nameof(ViewModel));

    public static readonly StyledProperty<object?> ContextProperty =
        AvaloniaProperty.Register<PluginWidgetSlot, object?>(nameof(Context));

    private MainWindowViewModel? _viewModel;

    public PluginWidgetSlot()
    {
        InitializeComponent();
    }

    public ObservableCollection<PluginSettingsEntry> Widgets { get; } = new();

    public string Slot
    {
        get => GetValue(SlotProperty);
        set => SetValue(SlotProperty, value);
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

        if (change.Property == SlotProperty)
        {
            Refresh();
        }
        else if (change.Property == ViewModelProperty)
        {
            OnViewModelChanged(change.NewValue as MainWindowViewModel);
        }
    }

    private void OnViewModelChanged(MainWindowViewModel? viewModel)
    {
        if (_viewModel is not null)
        {
            _viewModel.Plugins.CollectionChanged -= OnPluginsChanged;
            foreach (var plugin in _viewModel.Plugins)
            {
                plugin.PropertyChanged -= OnPluginPropertyChanged;
            }
        }

        _viewModel = viewModel;

        if (_viewModel is not null)
        {
            _viewModel.Plugins.CollectionChanged += OnPluginsChanged;
            foreach (var plugin in _viewModel.Plugins)
            {
                plugin.PropertyChanged += OnPluginPropertyChanged;
            }
        }

        Refresh();
    }

    private void OnPluginsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (var item in e.OldItems.OfType<PluginSettingsEntry>())
            {
                item.PropertyChanged -= OnPluginPropertyChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (var item in e.NewItems.OfType<PluginSettingsEntry>())
            {
                item.PropertyChanged += OnPluginPropertyChanged;
            }
        }

        Refresh();
    }

    private void OnPluginPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PluginSettingsEntry.IsEnabled) ||
            e.PropertyName is nameof(PluginSettingsEntry.WidgetSlots))
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        Widgets.Clear();
        if (_viewModel is null || string.IsNullOrWhiteSpace(Slot))
        {
            return;
        }

        foreach (var plugin in _viewModel.GetWidgetPlugins(Slot))
        {
            Widgets.Add(plugin);
        }
    }
}
