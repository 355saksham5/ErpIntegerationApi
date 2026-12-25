using System.Net;
using System.Text.Json;

using ErpIntegerationApi.Models.Dtos;
using Microsoft.Extensions.Options;

namespace ErpIntegerationApi.Business;

public sealed class GeminiBillDocumentLlmClient : IBillDocumentLlmClient
{
    private const int MaxDocumentSizeBytes = 10 * 1024 * 1024;
    private const int MaxOutputTokens = 4000;

    private static readonly HashSet<string> SupportedContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf",
            "image/jpeg",
            "image/png"
        };

    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiBillDocumentLlmClient> _logger;

    public GeminiBillDocumentLlmClient(
        HttpClient httpClient,
        IOptions<GeminiOptions> options,
        ILogger<GeminiBillDocumentLlmClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string> ExtractDocumentAsync(
        byte[] documentBytes,
        string fileName,
        string contentType,
        string systemPrompt,
        CancellationToken cancellationToken = default)
    {
        ValidateInput(documentBytes, fileName, contentType, systemPrompt);

        var baseUrl = _options.BaseUrl.TrimEnd('/') + "/";
        var endpoint =
            $"models/{Uri.EscapeDataString(_options.Model)}:generateContent";

        var requestUri = new Uri(new Uri(baseUrl), endpoint);

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
        request.Headers.TryAddWithoutValidation(
            "x-goog-api-key",
            _options.ApiKey);

        var prompt = systemPrompt + Environment.NewLine + Environment.NewLine +
            "Extract the supplier invoice information from the attached document. " +
            "Follow the requested schema exactly. Return valid JSON only. " +
            "Do not wrap the JSON in Markdown code fences. Do not invent values; " +
            "use null or the schema's specified empty value when information is absent.";

        request.Content = JsonContent.Create(new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new object[]
                    {
                        new { text = prompt },
                        new
                        {
                            inlineData = new
                            {
                                mimeType = contentType,
                                data = Convert.ToBase64String(documentBytes)
                            }
                        }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                maxOutputTokens = MaxOutputTokens,
                responseMimeType = "application/json"
            }
        });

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

            var requestId =
                response.Headers.TryGetValues("x-request-id", out var ids)
                    ? ids.FirstOrDefault()
                    : null;

            _logger.LogError(
                "Gemini invoice extraction failed. HTTP {StatusCode}; " +
                "Provider message: {ProviderMessage}; RequestId: {RequestId}",
                (int)response.StatusCode,
                providerMessage,
                requestId);

            var safeMessage = response.StatusCode switch
            {
                HttpStatusCode.TooManyRequests =>
                    "Gemini request quota or rate limit was reached. Check your Google AI Studio quota and billing settings.",

                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    "Gemini authentication failed. Check the configured Gemini API key and API access.",

                _ =>
                    $"Gemini document extraction failed with HTTP {(int)response.StatusCode}."
            };

            throw new HttpRequestException(
                $"{safeMessage} Provider details: {providerMessage}",
                null,
                response.StatusCode);
        }

        using var document = JsonDocument.Parse(responseContent);

        var extractedText = ExtractCandidateText(document.RootElement);

        if (string.IsNullOrWhiteSpace(extractedText))
        {
            var finishReason = TryGetFinishReason(document.RootElement);

            _logger.LogError(
                "Gemini returned no text for invoice {FileName}. Finish reason: {FinishReason}",
                Path.GetFileName(fileName),
                finishReason);

            throw new InvalidOperationException(
                "Gemini returned an empty document extraction response. " +
                $"Finish reason: {finishReason ?? "not provided"}.");
        }

        LogTokenUsage(document.RootElement);

        return extractedText.Trim();
    }

    private void ValidateInput(
        byte[] documentBytes,
        string fileName,
        string contentType,
        string systemPrompt)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException(
                "Gemini API key is not configured.");

        if (string.IsNullOrWhiteSpace(_options.Model))
            throw new InvalidOperationException(
                "Gemini model is not configured.");

        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
            throw new InvalidOperationException(
                "Gemini base URL is not configured.");

        if (documentBytes is null || documentBytes.Length == 0)
            throw new ArgumentException(
                "The uploaded document is empty.",
                nameof(documentBytes));

        if (documentBytes.Length > MaxDocumentSizeBytes)
            throw new ArgumentException(
                "The document cannot exceed 10 MB.",
                nameof(documentBytes));

        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException(
                "File name is required.",
                nameof(fileName));

        if (string.IsNullOrWhiteSpace(contentType) ||
            !SupportedContentTypes.Contains(contentType))
        {
            throw new ArgumentException(
                "Only PDF, JPEG and PNG documents are supported.",
                nameof(contentType));
        }

        if (string.IsNullOrWhiteSpace(systemPrompt))
            throw new ArgumentException(
                "System prompt cannot be empty.",
                nameof(systemPrompt));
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
            using var errorDocument =
                JsonDocument.Parse(responseContent);

            if (errorDocument.RootElement.TryGetProperty(
                    "error",
                    out var error) &&
                error.TryGetProperty("message", out var message))
            {
                return message.GetString();
            }
        }
        catch (JsonException)
        {
            // Avoid logging the full response because it may contain sensitive data.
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
            "Gemini invoice extraction usage. Model: {Model}, Input: {InputTokens}, Output: {OutputTokens}, Total: {TotalTokens}",
            _options.Model,
            inputTokens,
            outputTokens,
            totalTokens);
    }
}