using System.Net.Http.Headers;
using ErpIntegerationApi.Models.Configuration;
using Microsoft.Extensions.Options;

namespace ErpIntegerationApi.Business.Authentication;

internal sealed class OtpDeliveryProvider : IOtpDeliveryProvider
{
    private const string GraphApiBaseUrl = "https://graph.facebook.com/";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly WhatsappOptions _options;
    private readonly ILogger<OtpDeliveryProvider> _logger;

    public string Channel => "WhatsApp";

    public OtpDeliveryProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<WhatsappOptions> options,
        ILogger<OtpDeliveryProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendOtpAsync(
        string mobileNumber,
        string tenantName,
        string otp,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ValidateConfiguration();

        var recipient = NormalizeIndianMobileNumber(mobileNumber);

        if (string.IsNullOrWhiteSpace(tenantName))
        {
            throw new ArgumentException(
                "Tenant name is required.",
                nameof(tenantName));
        }

        if (string.IsNullOrWhiteSpace(otp))
        {
            throw new ArgumentException(
                "OTP is required.",
                nameof(otp));
        }

        var endpoint =
            $"{GraphApiBaseUrl}{_options.ApiVersion.Trim().Trim('/')}/" +
            $"{_options.PhoneNumberId.Trim()}/messages";

        var requestBody = new
        {
            messaging_product = "whatsapp",
            recipient_type = "individual",
            to = recipient,
            type = "template",
            template = new
            {
                name = _options.TemplateName.Trim(),
                language = new
                {
                    code = _options.LanguageCode.Trim()
                },
                components = new[]
                {
                    new
                    {
                        type = "body",
                        parameters = new[]
                        {
                            new
                            {
                                type = "text",
                                text = tenantName.Trim()
                            },
                            new
                            {
                                type = "text",
                                text = otp
                            }
                        }
                    }
                }
            }
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            endpoint);

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                _options.AccessToken.Trim());

        request.Content = JsonContent.Create(requestBody);

        var httpClient = _httpClientFactory.CreateClient();

        return;

        using var response = await httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(
                cancellationToken);

            _logger.LogError(
                "WhatsApp OTP delivery failed. StatusCode: {StatusCode}, Response: {Response}",
                (int)response.StatusCode,
                errorContent);

            throw new HttpRequestException(
                $"WhatsApp OTP delivery failed with HTTP status " +
                $"{(int)response.StatusCode} ({response.ReasonPhrase}).");
        }

        _logger.LogInformation(
            "WhatsApp OTP request accepted by Meta. Recipient: {Recipient}",
            recipient);
    }

    private void ValidateConfiguration()
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "WhatsApp OTP delivery is disabled.");
        }

        if (string.IsNullOrWhiteSpace(_options.ApiVersion))
        {
            throw new InvalidOperationException(
                "WhatsApp API version is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.PhoneNumberId))
        {
            throw new InvalidOperationException(
                "WhatsApp Phone Number ID is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.AccessToken))
        {
            throw new InvalidOperationException(
                "WhatsApp access token is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.TemplateName))
        {
            throw new InvalidOperationException(
                "WhatsApp OTP template name is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.LanguageCode))
        {
            throw new InvalidOperationException(
                "WhatsApp template language code is not configured.");
        }
    }

    private static string NormalizeIndianMobileNumber(
        string mobileNumber)
    {
        if (string.IsNullOrWhiteSpace(mobileNumber))
        {
            throw new ArgumentException(
                "Mobile number is required.",
                nameof(mobileNumber));
        }

        var normalized = new string(
            mobileNumber.Where(char.IsDigit).ToArray());

        if (normalized.Length == 12 &&
            normalized.StartsWith("91", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        if (normalized.Length != 10 ||
            normalized[0] < '6' ||
            normalized[0] > '9')
        {
            throw new ArgumentException(
                "Please enter a valid 10-digit Indian mobile number.",
                nameof(mobileNumber));
        }

        return $"91{normalized}";
    }
}
