using ErpIntegerationApi.Business;
using ErpIntegerationApi.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegerationApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[ProducesErrorResponseType(typeof(ProblemDetails))]
[Authorize]
public sealed class BillingController : ControllerBase
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    private readonly IBillImportService _billImportService;
    private readonly ISalesBillingService _salesBillingService;
    private readonly IVoiceBillMatchingService _voiceBillMatchingService;
    private readonly IVoiceBillInterpretationService _voiceBillInterpretationService;
    private readonly ILogger<BillingController> _logger;

    public BillingController(
        IBillImportService billImportService,
        ISalesBillingService salesBillingService,
        IVoiceBillMatchingService voiceBillMatchingService,
        IVoiceBillInterpretationService voiceBillInterpretationService,
        ILogger<BillingController> logger)
    {
        _billImportService = billImportService;
        _salesBillingService = salesBillingService;
        _voiceBillMatchingService = voiceBillMatchingService;
        _voiceBillInterpretationService = voiceBillInterpretationService;
        _logger = logger;
    }


    // =====================================================
    // VOICE BILL INTERPRETATION
    // =====================================================

    /// <summary>
    /// Converts an English, Hindi or Hinglish transcript into editable
    /// product descriptions, quantities and units. This endpoint does not
    /// match products, save a bill or change inventory.
    /// </summary>
    [HttpPost("voice-interpret")]
    [ProducesResponseType(typeof(VoiceBillInterpretationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> InterpretVoiceBillAsync(
        [FromBody] VoiceBillInterpretationRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Transcript))
        {
            return BadRequest(new
            {
                success = false,
                message = "Please provide the spoken or typed bill details."
            });
        }

        try
        {
            var result = await _voiceBillInterpretationService.InterpretAsync(
                request,
                cancellationToken);

            return Ok(new
            {
                success = true,
                message = "Voice bill details interpreted successfully.",
                data = result
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to interpret voice bill transcript.");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    success = false,
                    message = "Unable to interpret the bill details. Please try again."
                });
        }
    }

    // =====================================================
    // VOICE BILL PRODUCT MATCHING
    // =====================================================

    /// <summary>
    /// Matches speech-to-text product lines against the authenticated
    /// tenant's inventory. This endpoint does not save a bill or change stock.
    /// </summary>
    [HttpPost("voice-match")]
    [ProducesResponseType(typeof(VoiceBillMatchingResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MatchVoiceBillAsync(
        [FromBody] VoiceBillMatchingRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Voice bill details are required."
            });
        }

        try
        {
            var result = await _voiceBillMatchingService.MatchAsync(
                request,
                cancellationToken);

            return Ok(new
            {
                success = true,
                message = "Voice bill products matched successfully.",
                data = result
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to match voice bill products.");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    success = false,
                    message = "Unable to match spoken products against inventory. Please try again."
                });
        }
    }

    // =====================================================
    // SALES BILLING
    // =====================================================

    /// <summary>
    /// Creates and saves a sales bill.
    /// The backend calculates prices and deducts stock transactionally.
    /// </summary>
    [HttpPost("sales")]
    [ProducesResponseType(typeof(SalesBillResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateSalesBillAsync(
        [FromBody] CreateSalesBillRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Bill details are required."
            });
        }

        try
        {
            var bill = await _salesBillingService.CreateBillAsync(
                request,
                cancellationToken);

            return Ok(new
            {
                success = true,
                message = "Sales bill saved successfully.",
                data = bill
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create sales bill.");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    success = false,
                    message = "Unable to save the sales bill. Please try again."
                });
        }
    }

    /// <summary>
    /// Retrieves an existing saved sales bill.
    /// Does not create or modify a bill.
    /// </summary>
    [HttpGet("sales/{billingLogId:guid}")]
    [ProducesResponseType(typeof(SalesBillResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSalesBillAsync(
        Guid billingLogId,
        CancellationToken cancellationToken)
    {
        try
        {
            var bill = await _salesBillingService.GetBillByIdAsync(
                billingLogId,
                cancellationToken);

            if (bill is null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Sales bill was not found."
                });
            }

            return Ok(new
            {
                success = true,
                data = bill
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to retrieve sales bill {BillingLogId}.",
                billingLogId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    success = false,
                    message = "Unable to retrieve the sales bill."
                });
        }
    }

    /// <summary>
    /// Returns customer-facing invoice data for an already saved bill.
    /// This endpoint never creates another bill.
    /// </summary>
    [HttpGet("sales/{billingLogId:guid}/print")]
    [ProducesResponseType(typeof(SalesInvoicePrintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSalesInvoiceForPrintAsync(
        Guid billingLogId,
        CancellationToken cancellationToken)
    {
        try
        {
            var bill = await _salesBillingService.GetBillByIdAsync(
                billingLogId,
                cancellationToken);

            if (bill is null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Sales bill was not found."
                });
            }

            var invoice = new SalesInvoicePrintDto
            {
                TenantName = bill.TenantName,
                BillSerialNumber = bill.BillSerialNumber,
                BillDate = bill.BillDate,
                CustomerName = bill.CustomerName,
                GrandTotal = bill.GrandTotal,
                Items = bill.Items.Select(item =>
                    new SalesInvoicePrintItemDto
                    {
                        RowNumber = item.RowNumber,
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        Unit = item.Unit,
                        SellingPrice = item.SellingPrice,
                        Total = item.Total
                    }).ToList()
            };

            return Ok(new
            {
                success = true,
                data = invoice
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to prepare invoice for bill {BillingLogId}.",
                billingLogId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    success = false,
                    message = "Unable to prepare the sales invoice."
                });
        }
    }

    // =====================================================
    // SUPPLIER BILL IMPORT
    // Existing endpoints preserved.
    // =====================================================

    /// <summary>
    /// Uploads a supplier invoice and generates an editable import preview.
    /// No inventory changes are performed by this endpoint.
    /// </summary>
    [HttpPost("Import/Preview")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> CreateImportPreviewAsync(
        [FromForm(Name = "file")] IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new
            {
                success = false,
                message = "Please select a supplier invoice."
            });
        }

        if (file.Length > MaxFileSize)
        {
            return StatusCode(
                StatusCodes.Status413PayloadTooLarge,
                new
                {
                    success = false,
                    message = "The invoice file cannot exceed 10 MB."
                });
        }

        var allowedContentTypes = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf",
            "image/jpeg",
            "image/png",
            "image/webp"
        };

        if (string.IsNullOrWhiteSpace(file.ContentType) ||
            !allowedContentTypes.Contains(file.ContentType))
        {
            return BadRequest(new
            {
                success = false,
                message = "Only PDF, JPEG, PNG and WebP files are supported."
            });
        }

        try
        {
            await using var stream = file.OpenReadStream();

            var detectedContentType = await DetectContentTypeAsync(
                stream,
                cancellationToken);

            if (detectedContentType is null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "The uploaded file is not a valid PDF, JPEG, PNG or WebP document."
                });
            }

            if (!string.Equals(
                    detectedContentType,
                    file.ContentType,
                    StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "The file content does not match its declared file type."
                });
            }

            stream.Position = 0;

            var safeFileName = Path.GetFileName(file.FileName);

            if (string.IsNullOrWhiteSpace(safeFileName))
                safeFileName = "supplier-invoice";

            var preview = await _billImportService.CreatePreviewAsync(
                stream,
                safeFileName,
                detectedContentType,
                cancellationToken);

            return Ok(new
            {
                success = true,
                message = "Supplier invoice preview generated successfully.",
                data = preview
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to generate supplier invoice preview.");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    success = false,
                    message = "Unable to process the supplier invoice. Please try again."
                });
        }
    }

    /// <summary>
    /// Retrieves a pending supplier invoice preview for the authenticated tenant.
    /// </summary>
    [HttpGet("Import/Preview/{importDraftId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetImportPreviewAsync(
        Guid importDraftId,
        CancellationToken cancellationToken)
    {
        try
        {
            var preview = await _billImportService.GetPreviewAsync(
                importDraftId,
                cancellationToken);

            if (preview is null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Import preview was not found or has expired."
                });
            }

            return Ok(new
            {
                success = true,
                data = preview
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to retrieve supplier invoice preview {ImportDraftId}.",
                importDraftId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    success = false,
                    message = "Unable to retrieve the invoice preview."
                });
        }
    }

    /// <summary>
    /// Confirms the supplier invoice and updates inventory transactionally.
    /// Only tenant admins can confirm an import.
    /// </summary>
    [HttpPost("Import/Confirm/{importDraftId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmImportAsync(
        Guid importDraftId,
        [FromBody] ConfirmBillImportRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Confirmation details are required."
            });
        }

        try
        {
            var confirmed = await _billImportService.ConfirmImportAsync(
                importDraftId,
                request,
                cancellationToken);

            if (!confirmed)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Import was not found, has expired, or has already been processed."
                });
            }

            return Ok(new
            {
                success = true,
                message = "Supplier invoice imported successfully."
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to confirm supplier import {ImportDraftId}.",
                importDraftId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    success = false,
                    message = "Unable to confirm the supplier invoice. No partial inventory changes should be retained."
                });
        }
    }

    private static async Task<string?> DetectContentTypeAsync(
        Stream stream,
        CancellationToken cancellationToken)
    {
        if (!stream.CanRead || !stream.CanSeek)
            return null;

        var header = new byte[12];

        var bytesRead = await stream.ReadAsync(
            header.AsMemory(0, header.Length),
            cancellationToken);

        stream.Position = 0;

        // PDF: %PDF-
        if (bytesRead >= 5 &&
            header[0] == 0x25 &&
            header[1] == 0x50 &&
            header[2] == 0x44 &&
            header[3] == 0x46 &&
            header[4] == 0x2D)
        {
            return "application/pdf";
        }

        // JPEG: FF D8 FF
        if (bytesRead >= 3 &&
            header[0] == 0xFF &&
            header[1] == 0xD8 &&
            header[2] == 0xFF)
        {
            return "image/jpeg";
        }

        // PNG signature.
        if (bytesRead >= 8 &&
            header[0] == 0x89 &&
            header[1] == 0x50 &&
            header[2] == 0x4E &&
            header[3] == 0x47 &&
            header[4] == 0x0D &&
            header[5] == 0x0A &&
            header[6] == 0x1A &&
            header[7] == 0x0A)
        {
            return "image/png";
        }

        // WebP: RIFF....WEBP
        if (bytesRead >= 12 &&
            header[0] == (byte)'R' &&
            header[1] == (byte)'I' &&
            header[2] == (byte)'F' &&
            header[3] == (byte)'F' &&
            header[8] == (byte)'W' &&
            header[9] == (byte)'E' &&
            header[10] == (byte)'B' &&
            header[11] == (byte)'P')
        {
            return "image/webp";
        }

        return null;
    }
}
