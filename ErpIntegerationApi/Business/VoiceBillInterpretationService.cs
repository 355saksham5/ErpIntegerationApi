using System.Text.Json;
using System.Text.Json.Serialization;
using ErpIntegerationApi.Models.Dtos;

namespace ErpIntegerationApi.Business;

public sealed class VoiceBillInterpretationService
    : IVoiceBillInterpretationService
{
    private const int MaxTranscriptLength = 5000;
    private const int MaxLines = 100;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private readonly ILlmClient _llmClient;
    private readonly ILogger<VoiceBillInterpretationService> _logger;

    public VoiceBillInterpretationService(
        ILlmClient llmClient,
        ILogger<VoiceBillInterpretationService> logger)
    {
        _llmClient = llmClient
            ?? throw new ArgumentNullException(nameof(llmClient));

        _logger = logger
            ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<VoiceBillInterpretationResponseDto> InterpretAsync(
        VoiceBillInterpretationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var transcript = request.Transcript?.Trim();

        if (string.IsNullOrWhiteSpace(transcript))
        {
            throw new ArgumentException(
                "Please provide the spoken or typed bill instruction.",
                nameof(request));
        }

        if (transcript.Length > MaxTranscriptLength)
        {
            throw new ArgumentException(
                $"The instruction cannot exceed {MaxTranscriptLength} characters.",
                nameof(request));
        }

        var language = NormalizeLanguage(request.Language);

        const string systemPrompt = """
            You are an intelligent product-line extraction assistant
            for a multi-tenant FMCG billing application.

            Your task is to understand a user's billing instruction and
            extract individual product lines.

            The user may speak or type in:
            - English
            - Hindi
            - Hinglish (Hindi and English mixed naturally)
            - Hindi written in Devanagari or Roman script
            - English product names mixed with Hindi quantity instructions.

            Understand natural conversational instructions, not just
            rigid command formats.

            Examples:

            Input:
            "Add 5 packets of Tata Salt and 2 boxes of Parle G."

            Output:
            {
              "items": [
                {
                  "lineNumber": 1,
                  "productDescription": "Tata Salt",
                  "quantity": 5,
                  "unit": "packet",
                  "warnings": []
                },
                {
                  "lineNumber": 2,
                  "productDescription": "Parle G",
                  "quantity": 2,
                  "unit": "box",
                  "warnings": []
                }
              ],
              "warnings": []
            }

            Input:
            "पाँच पैकेट टाटा नमक और दो बॉक्स पारले जी डाल दो।"

            Output:
            {
              "items": [
                {
                  "lineNumber": 1,
                  "productDescription": "टाटा नमक",
                  "quantity": 5,
                  "unit": "packet",
                  "warnings": []
                },
                {
                  "lineNumber": 2,
                  "productDescription": "पारले जी",
                  "quantity": 2,
                  "unit": "box",
                  "warnings": []
                }
              ],
              "warnings": []
            }

            Input:
            "3 packet Maggi aur 2 box biscuit add kar do."

            Output:
            {
              "items": [
                {
                  "lineNumber": 1,
                  "productDescription": "Maggi",
                  "quantity": 3,
                  "unit": "packet",
                  "warnings": []
                },
                {
                  "lineNumber": 2,
                  "productDescription": "biscuit",
                  "quantity": 2,
                  "unit": "box",
                  "warnings": []
                }
              ],
              "warnings": []
            }

            IMPORTANT EXTRACTION RULES:

            1. Extract only products the user intends to add to the bill.
            2. Separate multiple products into individual lines.
            3. Understand numbers spoken in English, Hindi and Hinglish.
            4. Convert clearly spoken number words into numeric quantities.
            5. Preserve the product name as spoken. Do not invent a
               brand, flavour, size, variant or pack quantity.
            6. Extract the unit separately from the product description.
            7. Normalize common unit expressions where their meaning
               is clear, for example:
               - packets, packet, पैकेट -> packet
               - boxes, box, डिब्बा -> box
               - pieces, piece, पीस -> pcs
               - kilograms, kilo, किलो -> kg
               - grams, gram, ग्राम -> g
               - litres, liter, लीटर -> l
               - millilitres, ml, मिलीलीटर -> ml
               - dozen, दर्जन -> dozen
            8. Do not confuse product pack size with bill quantity.
               For example, "2 packets of 500 gram salt" means:
               quantity = 2, unit = packet, productDescription = salt
               with the 500 gram detail retained in the description
               if it is relevant to identify the product.
            9. If quantity is unclear, return null. Never assume 1.
            10. If unit is unclear, return null. Never invent a unit.
            11. If a product name is unclear, preserve the best
                understandable description and add a warning.
            12. Do not generate product IDs, prices, MRP, cost price,
                margins, stock quantities or selling prices.
            13. Do not calculate prices or inventory values.
            14. Ignore conversational filler such as "please add",
                "bill bana do", "add kar do" and similar phrases.
            15. Do not interpret corrections as additional products.
                For example, "make that 5, not 3" updates the quantity
                of the relevant line.
            16. Do not create duplicate lines when the user repeats
                a product as a correction.
            17. If the instruction contains no identifiable product,
                return an empty items array and explain in warnings.
            18. Return no more than 100 product lines.
            19. Return valid JSON only. Do not use Markdown fences,
                comments or explanatory text outside JSON.

            Required JSON structure:

            {
              "items": [
                {
                  "lineNumber": 1,
                  "productDescription": "Product name",
                  "quantity": 2,
                  "unit": "packet",
                  "warnings": []
                }
              ],
              "warnings": []
            }

            The quantity property must be a number or null.
            The unit property must be a string or null.
            """;

        var userPrompt = JsonSerializer.Serialize(new
        {
            language,
            instruction = transcript
        });

        string aiResponse;

        try
        {
            aiResponse = await _llmClient.GetCompletionAsync(
                systemPrompt,
                userPrompt,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "AI voice bill interpretation failed.");

            throw new InvalidOperationException(
                "Unable to understand the bill instruction. Please try again.",
                ex);
        }

        var parsedResponse = DeserializeResponse(aiResponse);

        return ValidateAndNormalize(parsedResponse);
    }

    private static VoiceBillInterpretationResponseDto DeserializeResponse(
        string response)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            throw new InvalidOperationException(
                "The AI returned an empty bill interpretation.");
        }

        var json = ExtractJson(response);

        try
        {
            var result =
                JsonSerializer.Deserialize<VoiceBillInterpretationResponseDto>(
                    json,
                    JsonOptions);

            return result ?? throw new InvalidOperationException(
                "The AI returned an invalid bill interpretation.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "The AI response could not be converted into bill products.",
                ex);
        }
    }

    private static string ExtractJson(string response)
    {
        var content = response.Trim();

        if (content.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewLine = content.IndexOf('\n');

            if (firstNewLine >= 0)
                content = content[(firstNewLine + 1)..];

            var closingFence = content.LastIndexOf("```",
                StringComparison.Ordinal);

            if (closingFence >= 0)
                content = content[..closingFence];
        }

        content = content.Trim();

        var firstBrace = content.IndexOf('{');
        var lastBrace = content.LastIndexOf('}');

        if (firstBrace < 0 || lastBrace <= firstBrace)
        {
            throw new InvalidOperationException(
                "The AI did not return a valid JSON object.");
        }

        return content[firstBrace..(lastBrace + 1)];
    }

    private static VoiceBillInterpretationResponseDto ValidateAndNormalize(
        VoiceBillInterpretationResponseDto response)
    {
        response.Items ??= [];
        response.Warnings ??= [];

        if (response.Items.Count > MaxLines)
        {
            throw new InvalidOperationException(
                "The interpreted bill contains too many product lines.");
        }

        var validItems = new List<VoiceBillInterpretedLineDto>();

        foreach (var item in response.Items)
        {
            if (item is null)
                continue;

            item.Warnings ??= [];

            item.ProductDescription =
                item.ProductDescription?.Trim() ?? string.Empty;

            item.Unit = NormalizeUnit(item.Unit);

            if (string.IsNullOrWhiteSpace(item.ProductDescription))
            {
                response.Warnings.Add(
                    $"Line {item.LineNumber}: Product name could not be understood.");

                continue;
            }

            if (item.Quantity is <= 0)
            {
                item.Warnings.Add(
                    "Quantity is missing or invalid. Please enter it manually.");

                item.Quantity = null;
            }

            if (string.IsNullOrWhiteSpace(item.Unit))
            {
                item.Warnings.Add(
                    "Unit could not be understood. Please select it manually.");

                item.Unit = null;
            }

            item.LineNumber = validItems.Count + 1;

            validItems.Add(item);
        }

        response.Items = validItems;

        return response;
    }

    private static string NormalizeLanguage(string? language)
    {
        return language?.Trim().ToLowerInvariant() switch
        {
            "en" or "english" => "en",
            "hi" or "hindi" => "hi",
            "hinglish" => "hinglish",
            _ => "auto"
        };
    }

    private static string? NormalizeUnit(string? unit)
    {
        if (string.IsNullOrWhiteSpace(unit))
            return null;

        var normalized = unit.Trim().ToLowerInvariant();

        return normalized switch
        {
            "packet" or "packets" or "pack" or "पैकेट" => "packet",
            "box" or "boxes" or "बॉक्स" or "डिब्बा" => "box",
            "piece" or "pieces" or "pc" or "pcs" or "पीस" => "pcs",
            "kg" or "kgs" or "kilogram" or "kilograms" or "kilo" or "किलो" => "kg",
            "g" or "gm" or "gms" or "gram" or "grams" or "ग्राम" => "g",
            "l" or "ltr" or "litre" or "liter" or "litres" or "liters" or "लीटर" => "l",
            "ml" or "millilitre" or "milliliter" or "मिलीलीटर" => "ml",
            "dozen" or "dozens" or "दर्जन" => "dozen",
            _ => normalized
        };
    }
}
