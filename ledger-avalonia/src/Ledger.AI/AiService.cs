using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Ledger.Core;
using Microsoft.Extensions.Logging;

namespace Ledger.AI;

public sealed record AiConnectionResult(bool Success, string Message);

public sealed class AiService
{
    private static readonly Uri OpenAiModelsEndpoint = new("https://api.openai.com/v1/models");
    private static readonly Uri AnthropicModelsEndpoint = new("https://api.anthropic.com/v1/models");
    private static readonly Uri OpenRouterModelsEndpoint = new("https://openrouter.ai/api/v1/models");
    private readonly HttpClient _httpClient;
    private readonly ILogger<AiService> _logger;

    public AiService(ILogger<AiService> logger)
    {
        _logger = logger;
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    public AiEncryptionStatus GetEncryptionStatus()
    {
        return new AiEncryptionStatus(false, "basic_text", false);
    }

    public Task<AiConnectionResult> TestConnectionAsync(
        string providerId,
        AiProviderSettings settings,
        CancellationToken cancellationToken = default)
    {
        return providerId.ToLowerInvariant() switch
        {
            AiProviderIds.Anthropic => TestAnthropicAsync(settings, cancellationToken),
            AiProviderIds.OpenAi => TestOpenAiAsync(settings, cancellationToken),
            AiProviderIds.Gemini => TestGeminiAsync(settings, cancellationToken),
            AiProviderIds.OpenRouter => TestOpenRouterAsync(settings, cancellationToken),
            _ => Task.FromResult(new AiConnectionResult(false, "Unknown provider."))
        };
    }

    private async Task<AiConnectionResult> TestOpenAiAsync(AiProviderSettings settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return new AiConnectionResult(false, "OpenAI API key is required.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, OpenAiModelsEndpoint);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", settings.ApiKey);
        if (!string.IsNullOrWhiteSpace(settings.Organization))
        {
            request.Headers.Add("OpenAI-Organization", settings.Organization);
        }

        return await SendRequestAsync(request, cancellationToken);
    }

    private async Task<AiConnectionResult> TestAnthropicAsync(AiProviderSettings settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return new AiConnectionResult(false, "Anthropic API key is required.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, AnthropicModelsEndpoint);
        request.Headers.Add("x-api-key", settings.ApiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");

        return await SendRequestAsync(request, cancellationToken);
    }

    private async Task<AiConnectionResult> TestGeminiAsync(AiProviderSettings settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return new AiConnectionResult(false, "Gemini API key is required.");
        }

        var url = new Uri($"https://generativelanguage.googleapis.com/v1beta/models?key={Uri.EscapeDataString(settings.ApiKey)}");
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        return await SendRequestAsync(request, cancellationToken);
    }

    private async Task<AiConnectionResult> TestOpenRouterAsync(AiProviderSettings settings, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, OpenRouterModelsEndpoint);
        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", settings.ApiKey);
        }

        request.Headers.Add("HTTP-Referer", "ledger://avalonia");
        request.Headers.Add("X-Title", "Ledger Avalonia");

        return await SendRequestAsync(request, cancellationToken);
    }

    private async Task<AiConnectionResult> SendRequestAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return new AiConnectionResult(true, "Connected.");
            }

            var message = await ReadErrorAsync(response, cancellationToken);
            return new AiConnectionResult(false, message ?? $"Connection failed ({(int)response.StatusCode}).");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "AI connection test failed.");
            return new AiConnectionResult(false, ex.Message);
        }
    }

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(content))
            {
                return null;
            }

            using var doc = JsonDocument.Parse(content);
            if (doc.RootElement.TryGetProperty("error", out var error))
            {
                if (error.TryGetProperty("message", out var message))
                {
                    return message.GetString();
                }

                return error.ToString();
            }

            if (doc.RootElement.TryGetProperty("message", out var rootMessage))
            {
                return rootMessage.GetString();
            }

            return content.Length > 200 ? content[..200] : content;
        }
        catch
        {
            return null;
        }
    }
}
