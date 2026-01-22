using Ledger.Core;
using Ledger.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Ledger.Services;

public sealed class PreviewService
{
    private readonly List<IPreviewProvider> _providers;

    public PreviewService(
        ProcessRunner processRunner,
        ILogger<PreviewService> logger)
    {
        _providers = new List<IPreviewProvider>
        {
            new LaravelPreviewProvider(processRunner, logger),
            new RailsPreviewProvider(processRunner, logger),
            new NodePreviewProvider(processRunner, logger)
        };
    }

    public async Task<IReadOnlyList<PreviewProviderInfo>> GetProvidersAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var list = new List<PreviewProviderInfo>();
        foreach (var provider in _providers)
        {
            var availability = await provider.IsAvailableAsync(repoPath, cancellationToken);
            list.Add(new PreviewProviderInfo(provider.Id, provider.Name, availability.IsAvailable, availability.Reason));
        }

        return list;
    }

    public async Task<PreviewResult> AutoPreviewAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        foreach (var provider in _providers)
        {
            var availability = await provider.IsAvailableAsync(repoPath, cancellationToken);
            if (availability.IsAvailable)
            {
                return await provider.StartAsync(repoPath, cancellationToken);
            }
        }

        return new PreviewResult(false, "No preview providers available.", null, null);
    }

    public async Task<PreviewResult> PreviewWithProviderAsync(string repoPath, string providerId, CancellationToken cancellationToken = default)
    {
        var provider = _providers.FirstOrDefault(p => p.Id == providerId);
        if (provider is null)
        {
            return new PreviewResult(false, "Provider not found.", null, providerId);
        }

        return await provider.StartAsync(repoPath, cancellationToken);
    }

    private interface IPreviewProvider
    {
        string Id { get; }
        string Name { get; }
        Task<(bool IsAvailable, string Reason)> IsAvailableAsync(string repoPath, CancellationToken cancellationToken);
        Task<PreviewResult> StartAsync(string repoPath, CancellationToken cancellationToken);
    }

    private abstract class PreviewProviderBase : IPreviewProvider
    {
        protected readonly ProcessRunner ProcessRunner;
        protected readonly ILogger Logger;

        protected PreviewProviderBase(ProcessRunner processRunner, ILogger logger)
        {
            ProcessRunner = processRunner;
            Logger = logger;
        }

        public abstract string Id { get; }
        public abstract string Name { get; }
        public abstract Task<(bool IsAvailable, string Reason)> IsAvailableAsync(string repoPath, CancellationToken cancellationToken);
        public abstract Task<PreviewResult> StartAsync(string repoPath, CancellationToken cancellationToken);
    }

    private sealed class NodePreviewProvider : PreviewProviderBase
    {
        public NodePreviewProvider(ProcessRunner processRunner, ILogger logger) : base(processRunner, logger) { }
        public override string Id => "node";
        public override string Name => "Node";

        public override Task<(bool IsAvailable, string Reason)> IsAvailableAsync(string repoPath, CancellationToken cancellationToken)
        {
            var packageJson = Path.Combine(repoPath, "package.json");
            return Task.FromResult(File.Exists(packageJson)
                ? (true, "package.json found")
                : (false, "package.json not found"));
        }

        public override Task<PreviewResult> StartAsync(string repoPath, CancellationToken cancellationToken)
        {
            return Task.FromResult(new PreviewResult(true, "Node preview detected. Start your dev server (npm run dev).", "http://localhost:3000", Id));
        }
    }

    private sealed class LaravelPreviewProvider : PreviewProviderBase
    {
        public LaravelPreviewProvider(ProcessRunner processRunner, ILogger logger) : base(processRunner, logger) { }
        public override string Id => "laravel";
        public override string Name => "Laravel";

        public override Task<(bool IsAvailable, string Reason)> IsAvailableAsync(string repoPath, CancellationToken cancellationToken)
        {
            var artisan = Path.Combine(repoPath, "artisan");
            return Task.FromResult(File.Exists(artisan)
                ? (true, "artisan found")
                : (false, "artisan not found"));
        }

        public override Task<PreviewResult> StartAsync(string repoPath, CancellationToken cancellationToken)
        {
            return Task.FromResult(new PreviewResult(true, "Laravel preview detected. Start your server (php artisan serve).", "http://localhost:8000", Id));
        }
    }

    private sealed class RailsPreviewProvider : PreviewProviderBase
    {
        public RailsPreviewProvider(ProcessRunner processRunner, ILogger logger) : base(processRunner, logger) { }
        public override string Id => "rails";
        public override string Name => "Rails";

        public override Task<(bool IsAvailable, string Reason)> IsAvailableAsync(string repoPath, CancellationToken cancellationToken)
        {
            var application = Path.Combine(repoPath, "config", "application.rb");
            return Task.FromResult(File.Exists(application)
                ? (true, "Rails application detected")
                : (false, "Rails config missing"));
        }

        public override Task<PreviewResult> StartAsync(string repoPath, CancellationToken cancellationToken)
        {
            return Task.FromResult(new PreviewResult(true, "Rails preview detected. Start your server (bin/dev).", "http://localhost:3000", Id));
        }
    }
}
