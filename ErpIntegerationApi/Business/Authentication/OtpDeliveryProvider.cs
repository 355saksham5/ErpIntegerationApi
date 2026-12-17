namespace ErpIntegerationApi.Business.Authentication;

internal sealed class OtpDeliveryProvider : IOtpDeliveryProvider
{
    public string Channel => "WhatsApp";
    private readonly ILogger<OtpDeliveryProvider> _logger;
    private readonly IWebHostEnvironment _environment;

    public OtpDeliveryProvider(
        ILogger<OtpDeliveryProvider> logger,
        IWebHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public Task SendOtpAsync(
        string mobileNumber,
        string otp,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogWarning(
            "DEVELOPMENT OTP for mobile number {MobileNumber}: {Otp}",
            mobileNumber,
            otp);

        return Task.CompletedTask;
    }
}