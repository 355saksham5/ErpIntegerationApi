namespace ErpIntegerationApi.Business.Authentication;

public interface IOtpService
{
    Task RequestOtpAsync(
        Guid tenantId,
        string mobileNumber,
        CancellationToken cancellationToken = default);

    Task<bool> VerifyOtpAsync(
        Guid tenantId,
        string mobileNumber,
        string otp,
        CancellationToken cancellationToken = default);
}