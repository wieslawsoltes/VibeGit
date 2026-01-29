using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using Ledger.App.Plugins;
using Ledger.App.Services;
using Ledger.App.ViewModels;
using Ledger.App.Views;
using Ledger.AI;
using Ledger.Core;
using Ledger.Git;
using Ledger.GitHub;
using Ledger.Insights;
using Ledger.Infrastructure;
using Ledger.Plugins;
using Ledger.Preview;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ledger.App;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
        var pluginHost = _serviceProvider.GetRequiredService<PluginHost>();
        foreach (var plugin in BuiltinPlugins.Create())
        {
            pluginHost.Register(plugin);
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit. 
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();
            desktop.MainWindow = new MainWindow
            {
                DataContext = _serviceProvider.GetRequiredService<MainWindowViewModel>(),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging();

        services.AddSingleton<AppPaths>();
        services.AddSingleton<ISettingsStore, JsonSettingsStore>();
        services.AddSingleton<IRepoSelectionService, RepoSelectionService>();
        services.AddSingleton<ProcessRunner>();
        services.AddSingleton<GitReadService>();
        services.AddSingleton<GitWriteService>();
        services.AddSingleton<GhService>();
        services.AddSingleton<AnalyticsService>();
        services.AddSingleton<MailmapService>();
        services.AddSingleton<ErdParserService>();
        services.AddSingleton<PreviewService>();
        services.AddSingleton<AiService>();
        services.AddSingleton<EventBus>();
        services.AddSingleton<PluginHost>();
        services.AddSingleton<PluginRegistryService>();
        services.AddSingleton<SecurityService>();
        services.AddSingleton<ThemeService>();

        services.AddSingleton<MainWindowViewModel>();
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}
