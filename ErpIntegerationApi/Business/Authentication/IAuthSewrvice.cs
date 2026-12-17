using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Business.Authentication;

public interface IAuthService
{
    Task RequestOtpAsync(
        Guid tenantId,
        string mobileNumber,
        CancellationToken cancellationToken = default);

    Task<TokenPairResult?> VerifyOtpAndLoginAsync(
        Guid tenantId,
        string mobileNumber,
        string name,
        string otp,
        string deviceId,
        string? deviceName,
        string? platform,
        CancellationToken cancellationToken = default);
}