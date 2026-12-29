namespace ErpIntegerationApi.Business.Authentication;

public interface IOtpDeliveryProvider
{
    string Channel { get; }

    Task SendOtpAsync(
        string mobileNumber,
        string tenantName,
        string otp,
        CancellationToken cancellationToken = default);
}