
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using ErpIntegerationApi.Models.Dtos;
using Microsoft.Extensions.Options;

namespace ErpIntegerationApi.Business;

public sealed class GeminiLlmClient : ILlmClient
{
    private const int MaxOutputTokens = 6000;

    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiLlmClient> _logger;

    public GeminiLlmClient(
        HttpClient httpClient,
        IOptions<GeminiOptions> options,
        ILogger<GeminiLlmClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string> GetCompletionAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        ValidateConfiguration(systemPrompt, userPrompt);

        var baseUrl = _options.BaseUrl.TrimEnd('/') + "/";
        var endpoint =
            $"models/{Uri.EscapeDataString(_options.Model)}:generateContent";

        var requestUri = new Uri(new Uri(baseUrl), endpoint);

        var requestBody = new
        {
            systemInstruction = new
            {
                parts = new[]
                {
                    new { text = systemPrompt }
                }
            },
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[]
                    {
                        new { text = userPrompt }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                maxOutputTokens = MaxOutputTokens,
                responseMimeType = "application/json"
            }
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            requestUri);

        request.Headers.TryAddWithoutValidation(
            "x-goog-api-key",
            _options.ApiKey);

        request.Content = JsonContent.Create(requestBody);

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        var responseContent = await response.Content.ReadAsStringAsync(
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var providerMessage =
                TryGetProviderErrorMessage(responseContent);

            _logger.LogError(
                "Gemini product matching failed. HTTP {StatusCode}. " +
                "Provider message: {ProviderMessage}",
                (int)response.StatusCode,
                providerMessage);

            var message = response.StatusCode switch
            {
                HttpStatusCode.TooManyRequests =>
                    "Gemini quota or rate limit reached during product matching.",

                HttpStatusCode.ServiceUnavailable =>
                    "Gemini is temporarily unavailable during product matching. Please retry later.",

                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    "Gemini authentication failed. Check the configured API key.",

                _ =>
                    $"Gemini product matching failed with HTTP {(int)response.StatusCode}."
            };

            throw new HttpRequestException(
                $"{message} Provider details: {providerMessage}",
                null,
                response.StatusCode);
        }

        using var document = JsonDocument.Parse(responseContent);

        var extractedText = ExtractCandidateText(document.RootElement);

        if (string.IsNullOrWhiteSpace(extractedText))
        {
            var finishReason = TryGetFinishReason(document.RootElement);

            _logger.LogError(
                "Gemini returned an empty product matching response. " +
                "Finish reason: {FinishReason}",
                finishReason);

            throw new InvalidOperationException(
                "Gemini returned an empty product matching response.");
        }

        LogTokenUsage(document.RootElement);

        return extractedText.Trim();
    }

    private void ValidateConfiguration(
        string systemPrompt,
        string userPrompt)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException(
                "Gemini API key is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.Model))
        {
            throw new InvalidOperationException(
                "Gemini model is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            throw new InvalidOperationException(
                "Gemini base URL is not configured.");
        }

        if (string.IsNullOrWhiteSpace(systemPrompt))
        {
            throw new ArgumentException(
                "System prompt cannot be empty.",
                nameof(systemPrompt));
        }

        if (string.IsNullOrWhiteSpace(userPrompt))
        {
            throw new ArgumentException(
                "User prompt cannot be empty.",
                nameof(userPrompt));
        }
    }

    private static string ExtractCandidateText(JsonElement root)
    {
        if (!root.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0)
        {
            return string.Empty;
        }

        var firstCandidate = candidates[0];

        if (!firstCandidate.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var textParts = new List<string>();

        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("text", out var text) &&
                text.ValueKind == JsonValueKind.String)
            {
                textParts.Add(text.GetString() ?? string.Empty);
            }
        }

        return string.Join(Environment.NewLine, textParts);
    }

    private static string? TryGetProviderErrorMessage(
        string responseContent)
    {
        try
        {
            using var document = JsonDocument.Parse(responseContent);

            if (document.RootElement.TryGetProperty(
                    "error",
                    out var error) &&
                error.TryGetProperty("message", out var message))
            {
                return message.GetString();
            }
        }
        catch (JsonException)
        {
            // Avoid logging the full response.
        }

        return "No provider error message was returned.";
    }

    private static string? TryGetFinishReason(JsonElement root)
    {
        if (root.TryGetProperty("candidates", out var candidates) &&
            candidates.ValueKind == JsonValueKind.Array &&
            candidates.GetArrayLength() > 0 &&
            candidates[0].TryGetProperty("finishReason", out var reason))
        {
            return reason.GetString();
        }

        return null;
    }

    private void LogTokenUsage(JsonElement root)
    {
        if (!root.TryGetProperty("usageMetadata", out var usage))
            return;

        var inputTokens =
            usage.TryGetProperty("promptTokenCount", out var input)
                ? input.GetInt32()
                : 0;

        var outputTokens =
            usage.TryGetProperty("candidatesTokenCount", out var output)
                ? output.GetInt32()
                : 0;

        var totalTokens =
            usage.TryGetProperty("totalTokenCount", out var total)
                ? total.GetInt32()
                : inputTokens + outputTokens;

        _logger.LogInformation(
            "Gemini product matching usage. Model: {Model}, Input: {InputTokens}, Output: {OutputTokens}, Total: {TotalTokens}",
            _options.Model,
            inputTokens,
            outputTokens,
            totalTokens);
    }
}
