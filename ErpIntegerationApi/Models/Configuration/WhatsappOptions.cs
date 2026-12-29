namespace ErpIntegerationApi.Models.Configuration;

public sealed class WhatsappOptions
{
    public const string SectionName = "WhatsApp";

    public bool Enabled { get; set; } = false;

    public string ApiVersion { get; set; } = string.Empty;

    public string PhoneNumberId { get; set; } = string.Empty;

    public string BusinessAccountId { get; set; } = string.Empty;

    public string AccessToken { get; set; } = string.Empty;

    public string TemplateName { get; set; } = string.Empty;

    public string LanguageCode { get; set; } = "en";

    public void Validate()
    {
        if (!Enabled)
            return;

        if (string.IsNullOrWhiteSpace(ApiVersion))
            throw new InvalidOperationException(
                "WhatsApp API version is not configured.");

        if (string.IsNullOrWhiteSpace(PhoneNumberId))
            throw new InvalidOperationException(
                "WhatsApp Phone Number ID is not configured.");

        if (string.IsNullOrWhiteSpace(AccessToken))
            throw new InvalidOperationException(
                "WhatsApp access token is not configured.");

        if (string.IsNullOrWhiteSpace(TemplateName))
            throw new InvalidOperationException(
                "WhatsApp template name is not configured.");

        if (string.IsNullOrWhiteSpace(LanguageCode))
            throw new InvalidOperationException(
                "WhatsApp language code is not configured.");
    }
}