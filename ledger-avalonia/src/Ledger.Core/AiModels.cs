using System.Collections.Generic;

namespace Ledger.Core;

public static class AiProviderIds
{
    public const string Anthropic = "anthropic";
    public const string OpenAi = "openai";
    public const string Gemini = "gemini";
    public const string OpenRouter = "openrouter";

    public static readonly IReadOnlyList<string> All = new[]
    {
        Anthropic,
        OpenAi,
        Gemini,
        OpenRouter
    };
}

public sealed record AiProviderSettings(
    string ApiKey,
    bool Enabled,
    string? Organization = null);

public sealed record AiProviders(
    AiProviderSettings? Anthropic = null,
    AiProviderSettings? OpenAi = null,
    AiProviderSettings? Gemini = null,
    AiProviderSettings? OpenRouter = null);

public sealed record AiDefaultModels(
    string Quick,
    string Balanced,
    string Powerful);

public sealed record AiDefaults(
    string Provider,
    AiDefaultModels Models);

public sealed record AiUsageRecord(
    string Date,
    string Provider,
    string Model,
    int InputTokens,
    int OutputTokens,
    double EstimatedCost);

public sealed record AiUsageSettings(
    bool TrackCosts,
    double? MonthlyBudget,
    IReadOnlyList<AiUsageRecord> History);

public sealed record AiSettings(
    AiProviders Providers,
    AiDefaults Defaults,
    AiUsageSettings? Usage);

public sealed record AiEncryptionStatus(
    bool Available,
    string Backend,
    bool IsStrong);

public sealed record AiUsageStats(
    double TotalCost,
    int TotalInputTokens,
    int TotalOutputTokens,
    int RequestCount);

public static class AiSettingsDefaults
{
    public static AiDefaultModels GetDefaultModels(string provider)
    {
        return provider.ToLowerInvariant() switch
        {
            AiProviderIds.OpenAi => new AiDefaultModels("gpt-4o-mini", "gpt-4o", "o1"),
            AiProviderIds.Gemini => new AiDefaultModels("gemini-2.0-flash", "gemini-2.0-pro", "gemini-2.5-pro"),
            AiProviderIds.OpenRouter => new AiDefaultModels("big-pickle", "big-pickle", "grok-code"),
            _ => new AiDefaultModels(
                "claude-3-5-haiku-20241022",
                "claude-sonnet-4-20250514",
                "claude-opus-4-20250514")
        };
    }

    public static AiSettings Create()
    {
        return new AiSettings(
            new AiProviders(),
            new AiDefaults(
                AiProviderIds.Anthropic,
                GetDefaultModels(AiProviderIds.Anthropic)),
            new AiUsageSettings(true, null, new List<AiUsageRecord>()));
    }
}
