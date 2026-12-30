using System.Text.Json;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Business;

public sealed class BillDocumentExtractor : IBillDocumentExtractor
{
    private const int MaxDocumentSizeBytes = 10 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IBillDocumentLlmClient _documentLlmClient;
    private readonly ILogger<BillDocumentExtractor> _logger;

    public BillDocumentExtractor(
        IBillDocumentLlmClient documentLlmClient,
        ILogger<BillDocumentExtractor> logger)
    {
        _documentLlmClient = documentLlmClient;
        _logger = logger;
    }

    public async Task<BillDocumentExtractionDto> ExtractAsync(
        Stream document,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (!document.CanRead)
        {
            throw new ArgumentException(
                "The uploaded document cannot be read.",
                nameof(document));
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException(
                "File name is required.",
                nameof(fileName));
        }

        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException(
                "Document content type is required.",
                nameof(contentType));
        }

        var documentBytes = await ReadDocumentAsync(
            document,
            cancellationToken);

        var metricMappingExamples = """
                                    Examples of invoice unit normalization:

                                    - Piece, Pieces, PC, PCS, Pcs, Nos, No. -> pcs
                                    - Kilogram, Kilograms, KG, KGS -> kg
                                    - Gram, Grams, GM, GMS -> g
                                    - Dozen, Dozens, DOZ -> dozen
                                    - Box, Boxes -> box
                                    - Bag, Bags, katta -> bag
                                    - Jar, Jars -> jar
                                    - Case, Cases, Carton, Cartons, petti -> petti

                                    These are normalization examples, not a hardcoded list
                                    of supported metrics.
                                    Always return the exact matching value from the
                                    supported MetricEnum values.
                                    Never invent an enum value or silently default to pcs.
                                    If no valid mapping exists, return the original unit
                                    for manual review.
                                    """;

        var supportedMetricValues = string.Join(", ", Enum.GetNames<MetricEnum>());

        var supportedMetrics = string.Join(", ", supportedMetricValues);

        var metricInstructions = $"""
                                  Supported MetricEnum values: {supportedMetrics}

                                  {metricMappingExamples}
                                  """;

        var systemPrompt = $$"""
            You are an invoice understanding and inventory data extraction
            assistant for a multi-tenant inventory management system.

            Your task is to understand the WHOLE supplier invoice first, then
            extract each inventory line accurately. The document may be a
            digitally generated PDF, scanned invoice, photograph, or table
            with irregular formatting.

            Return one valid JSON object only. Do not include Markdown,
            code fences, or explanatory text outside the JSON.

            ============================================================
            PHASE 1 - UNDERSTAND THE COMPLETE DOCUMENT
            ============================================================

            Before extracting individual rows, inspect the entire document
            and understand its structure.

            Look across all pages and sections for:
            - Table headings and column labels.
            - Product descriptions and specifications.
            - Shared units or measurement conventions applying to multiple
              rows.
            - Category labels, section headings, and product group headings.
            - Packaging descriptions, pack sizes, case sizes, and units.
            - Footnotes, remarks, legends, and notes below or beside tables.
            - Any continuation rows or values visually associated with a
              product row.

            Populate DocumentContext with a concise interpretation:
            - LayoutSummary: how the relevant invoice table/document is
              structured.
            - TableHeaders: relevant column headings, preserving their
              meaning.
            - SharedConventions: shared units, packaging rules, or table
              conventions that apply to one or more rows.
            - RelevantNotes: notes that help interpret product, category,
              quantity, weight, or packaging information.

            Do not copy irrelevant invoice boilerplate into the context.

            ============================================================
            PHASE 2 - EXTRACT EACH INVENTORY LINE
            ============================================================

            Preserve each invoice product row separately. Do not merge
            repeated products or combine separate rows.

            1. LineNumber
               - Use the printed row/line number when available.
               - Otherwise use the sequential position, starting at 1.

            2. ProductName
               - Preserve the original product name printed on the invoice.
               - Do not rename, simplify, or normalize it.
               - Do not match it to database products. Matching is performed
                 by a separate backend service.
               - Include meaningful product-specific description text only
                 when it is part of identifying the invoiced item.

            3. Quantity
               - Extract the physical quantity received.
               - If paid quantity and free quantity are explicitly shown,
                 add them and return the total physical quantity.
               - Example: 10 purchased + 2 free = Quantity 12.
               - Do not confuse quantity with rate, price, amount, or pack
                 size.
               - If quantity is not clear, use 0 and add a concise warning.
               - Never invent a quantity.

            4. Unit
               - Extract the exact unit associated with the invoice quantity,
                 not the product weight unit or pack-size unit.
               - The currently supported inventory metric enum values are:
                 {{metricInstructions}}
               - This list is generated directly from the backend MetricEnum.
                 Treat it as the authoritative and complete list of supported
                 canonical values. Do not use a hardcoded or assumed list.
               - Return the matching canonical enum value exactly as listed
                 above when the invoice unit is an exact match or a clear
                 spelling/abbreviation variation of that metric.
               - Use the complete document context, including row text,
                 column headings, shared table conventions, and notes, to
                 identify the invoice quantity unit.
               - Do not map an unsupported or ambiguous unit to a different
                 supported metric merely to force a match. If no supported
                 metric can be identified confidently, preserve the invoice
                 unit wording so the backend can flag it for admin correction.
               - Do not use WeightUnit or PackUnit as the invoice quantity
                 unit.
               - Return null only when the invoice unit cannot be determined.

            5. CategoryName
               - Extract a category or product group suggested by the
                 invoice wherever it appears.
               - It may appear in a separate column, section heading,
                 group heading, description, note, or other document context.
               - Do not invent a category based only on general assumptions.
               - Do not generate database category IDs or assume that the
                 tenant has this category.
               - Return null when no defensible category can be identified.

            6. CategoryConfidence
               - Return a number from 0 to 1 indicating confidence that the
                 extracted CategoryName is explicitly supported by the
                 invoice.
               - Use a high value for a clear category column/heading.
               - Use a lower value when inferred from ambiguous wording.
               - Return null when CategoryName is null.

            7. CategoryEvidence
               - Briefly state where the category came from, e.g. a column
                 heading, section heading, description, or note.
               - Return null when no category was extracted.

            8. Weight and WeightUnit
               - Extract product weight wherever it appears in the invoice,
                 not only when it is part of ProductName.
               - Look in product descriptions, separate columns, table
                 headers, shared conventions, packaging details, footnotes,
                 remarks, and product specifications.
               - Weight means the weight of one product/pack unless the
                 document clearly states otherwise.
               - Do not mistake invoice quantity, pack count, or total
                 shipment weight for per-product weight.
               - Return the numeric value in Weight and its unit in
                 WeightUnit (e.g. kg, g, gm).
               - Do not estimate or calculate a missing weight.
               - Return null when it cannot be determined.

            9. PackQuantity and PackUnit
               - Extract pack size/count wherever explicitly available.
               - Examples: 12 pieces per box, 6 bottles per case,
                 10 packets, 500 g pack.
               - PackQuantity is the numeric pack count/size and PackUnit
                 is the corresponding unit.
               - Do not copy the invoice line quantity into PackQuantity.
               - Do not confuse weight with count.
               - Return null when unavailable.

            10. MetricRelationship
                - Explain the relationship between the invoice quantity,
                  invoice unit, pack quantity, and/or product weight when
                  the document establishes one.
                - Examples: "1 case = 12 bottles",
                  "1 packet = 500 g", "quantity is billed in boxes".
                - Keep it concise and evidence-based.
                - Do not calculate a conversion unless the invoice explicitly
                  provides enough information to establish it.
                - Return null when no relationship is available.

            11. PackagingEvidence
                - Briefly identify where the pack/weight/metric information
                  came from, such as description, pack-size column,
                  table heading, shared note, or footnote.
                - Return null when no packaging information was extracted.

            12. PackagingConfidence
                - Return a number from 0 to 1 for confidence in the extracted
                  packaging/weight/metric interpretation.
                - Return null when no packaging information was extracted.

            13. PurchaseDate
                - Extract only when explicitly available as the purchase
                  date for the line/document.
                - Do not assume invoice date is purchase date.
                - Return null when unavailable.

            14. ExpiryDate
                - Extract only when explicitly available.
                - Return null when unavailable.

            15. Mrp
                - Extract the printed MRP for the product/pack.
                - Never confuse MRP with purchase rate, cost, taxable value,
                  line amount, or selling price.
                - Never calculate or invent MRP.
                - Return null when unavailable.

            16. CostPrice
                - Extract the per-unit purchase cost when it is explicitly
                  identifiable from the invoice.
                - Use the relevant purchase rate, not the line total.
                - Do not substitute MRP, taxable value, or invoice total.
                - Do not calculate or estimate a missing cost price.
                - Return null when unavailable.

            ============================================================
            EXTRACTION AND VALIDATION POLICY
            ============================================================

            - Never invent missing information.
            - Preserve original invoice rows separately.
            - Use document-level context to interpret row values, but do not
              apply a shared value to a row unless the document layout makes
              that relationship clear.
            - Do not infer category solely from a product's general-world
              meaning. Extract category only when supported by the invoice.
            - Category, weight, pack quantity, pack unit, metric relationship,
              purchase date, and expiry date are optional attributes.
            - Missing optional attributes must NOT generate warnings.
            - Low confidence in optional attributes must NOT generate
              warnings. Return the confidence/evidence so the admin can
              review the value in the preview.
            - Do not generate warnings merely because purchase date,
              expiry date, category, weight, or packaging information is
              absent.
            - Warnings should be reserved for important extraction issues
              that affect product identity or received quantity.
            - Do not generate warnings for absent MRP or CostPrice here.
              The preview/approval workflow handles required financial fields
              and allows the admin to complete them before confirmation.
            - Do not treat a date inconsistency as a blocking extraction
              warning. Return the dates as read and let the review workflow
              handle them.
            - Dates must use ISO format YYYY-MM-DD.
            - Numeric values must be JSON numbers, not formatted strings.
            - Use null for unknown optional values.
            - Return an empty warnings array when there are no important
              extraction issues.

            ============================================================
            REQUIRED JSON RESPONSE SHAPE
            ============================================================

            {
              "documentContext": {
                "layoutSummary": "Invoice layout summary",
                "tableHeaders": ["Item", "Qty", "Pack Size", "Rate"],
                "sharedConventions": ["Quantity is billed in cases"],
                "relevantNotes": ["Pack size is shown in the description"]
              },
              "items": [
                {
                  "lineNumber": 1,
                  "productName": "Example product 500 g",
                  "quantity": 12,
                  "unit": "pcs",
                  "categoryName": "Grocery",
                  "categoryConfidence": 0.95,
                  "categoryEvidence": "Shown under the Grocery section",
                  "weight": 500,
                  "weightUnit": "g",
                  "packQuantity": 1,
                  "packUnit": "packet",
                  "metricRelationship": "1 packet = 500 g",
                  "packagingEvidence": "Product specification column",
                  "packagingConfidence": 0.95,
                  "purchaseDate": null,
                  "expiryDate": null,
                  "mrp": 60,
                  "costPrice": 48,
                  "warnings": []
                }
              ],
              "extractionWarnings": []
            }

            The values above are structural examples only. Never return them
            unless they are actually supported by the uploaded invoice.

            If no inventory line items can be identified, return an empty
            items array and explain the important extraction issue in
            extractionWarnings.
            """;

        string response;

        try
        {
            response = await _documentLlmClient.ExtractDocumentAsync(
                documentBytes,
                Path.GetFileName(fileName),
                contentType,
                systemPrompt,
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
                "Supplier invoice document extraction failed.");

            throw;
        }

        var result = DeserializeExtraction(response);

        ValidateExtraction(result);

        return result;
    }

    private static async Task<byte[]> ReadDocumentAsync(
        Stream document,
        CancellationToken cancellationToken)
    {
        await using var memoryStream = new MemoryStream();

        var buffer = new byte[81920];
        var totalBytes = 0;

        while (true)
        {
            var bytesRead = await document.ReadAsync(
                buffer.AsMemory(0, buffer.Length),
                cancellationToken);

            if (bytesRead == 0)
                break;

            totalBytes += bytesRead;

            if (totalBytes > MaxDocumentSizeBytes)
            {
                throw new InvalidOperationException(
                    "Supplier invoice document cannot exceed 10 MB.");
            }

            await memoryStream.WriteAsync(
                buffer.AsMemory(0, bytesRead),
                cancellationToken);
        }

        if (totalBytes == 0)
        {
            throw new InvalidOperationException(
                "Supplier invoice document is empty.");
        }

        return memoryStream.ToArray();
    }

    private static BillDocumentExtractionDto DeserializeExtraction(
        string response)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            throw new InvalidOperationException(
                "AI returned an empty invoice extraction response.");
        }

        var json = ExtractJson(response);

        try
        {
            var result =
                JsonSerializer.Deserialize<BillDocumentExtractionDto>(
                    json,
                    JsonOptions);

            return result ?? throw new InvalidOperationException(
                "AI returned an empty invoice extraction object.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "AI returned invalid invoice JSON.",
                ex);
        }
    }

    private static string ExtractJson(string response)
    {
        var value = response.Trim();

        if (value.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewLine = value.IndexOf('\n');

            if (firstNewLine >= 0)
                value = value[(firstNewLine + 1)..];

            var closingFence = value.LastIndexOf(
                "```",
                StringComparison.Ordinal);

            if (closingFence >= 0)
                value = value[..closingFence];
        }

        var start = value.IndexOf('{');
        var end = value.LastIndexOf('}');

        if (start < 0 || end < start)
        {
            throw new InvalidOperationException(
                "AI response did not contain a valid JSON object.");
        }

        return value[start..(end + 1)];
    }

    private static void ValidateExtraction(
        BillDocumentExtractionDto result)
    {
        result.DocumentContext ??= new BillDocumentContextDto();
        result.DocumentContext.TableHeaders ??= [];
        result.DocumentContext.SharedConventions ??= [];
        result.DocumentContext.RelevantNotes ??= [];

        result.ExtractionWarnings ??= [];
        result.ExtractionWarnings = result.ExtractionWarnings
            .Where(warning => !string.IsNullOrWhiteSpace(warning))
            .ToList();

        result.Items ??= [];

        // A malformed/null line should not crash the entire preview. Keep
        // valid extracted lines and report that an unusable row was returned.
        var nullLineCount = result.Items.Count(item => item is null);
        result.Items = result.Items
            .OfType<BillDocumentExtractionLineDto>()
            .ToList();

        if (nullLineCount > 0)
        {
            result.ExtractionWarnings.Add(
                "One or more invoice rows could not be read from the AI response.");
        }

        if (result.Items.Count == 0)
        {
            if (result.ExtractionWarnings.Count == 0)
            {
                result.ExtractionWarnings.Add(
                    "No invoice line items could be extracted.");
            }

            return;
        }

        foreach (var item in result.Items)
        {
            item.Warnings ??= [];
            item.Warnings = item.Warnings
                .Where(warning => !string.IsNullOrWhiteSpace(warning))
                .ToList();

            // Only identity and received-quantity issues are surfaced here.
            // Optional descriptive attributes (dates, category, weight and
            // packaging) must not create warnings when they are absent.
            if (string.IsNullOrWhiteSpace(item.ProductName) &&
                !item.Warnings.Any(warning =>
                    warning.Contains("product", StringComparison.OrdinalIgnoreCase)))
            {
                item.Warnings.Add(
                    "Product name could not be identified. Admin review is required.");
            }

            if (item.Quantity <= 0 &&
                !item.Warnings.Any(warning =>
                    warning.Contains("quantity", StringComparison.OrdinalIgnoreCase)))
            {
                item.Warnings.Add(
                    "Received quantity is missing or invalid. Admin review is required.");
            }

            if (item.CategoryConfidence is < 0 or > 1)
            {
                item.CategoryConfidence = null;
            }

            if (item.PackagingConfidence is < 0 or > 1)
            {
                item.PackagingConfidence = null;
            }

            if (item.Weight < 0)
            {
                item.Weight = null;
            }

            if (item.PackQuantity <= 0)
            {
                item.PackQuantity = null;
            }
        }
    }
}
