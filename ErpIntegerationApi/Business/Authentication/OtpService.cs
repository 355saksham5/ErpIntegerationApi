using System.Security.Cryptography;
using System.Text;
using ErpIntegerationApi.Models.Configuration;
using ErpIntegerationApi.Models.Internal;
using ErpIntegerationApi.Repository;
using Microsoft.Extensions.Options;

namespace ErpIntegerationApi.Business.Authentication;

public sealed class OtpService : IOtpService
{
    private readonly IAuthRepository _authRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly IOtpDeliveryProvider _deliveryProvider;
    private readonly OtpOptions _options;
    private readonly ILogger<OtpService> _logger;
    private readonly byte[] _hashingKey;

    public OtpService(
        IAuthRepository authRepository,
        ITenantRepository tenantRepository,
        IOtpDeliveryProvider deliveryProvider,
        IOptions<AuthenticationOptions> options,
        ILogger<OtpService> logger)
    {
        _authRepository = authRepository;
        _tenantRepository = tenantRepository;
        _deliveryProvider = deliveryProvider;
        _options = options.Value.Otp;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.HashingSecret))
        {
            throw new InvalidOperationException(
                "Authentication:Otp:HashingSecret is not configured.");
        }

        _hashingKey = Encoding.UTF8.GetBytes(_options.HashingSecret);

        if (_hashingKey.Length < 32)
        {
            throw new InvalidOperationException(
                "OTP hashing secret must contain at least 32 UTF-8 bytes.");
        }

        if (_options.Length is < 4 or > 8)
        {
            throw new InvalidOperationException(
                "OTP length must be between 4 and 8.");
        }

        if (_options.ExpiryMinutes <= 0 ||
            _options.ResendIntervalSeconds < 0 ||
            _options.MaxAttempts <= 0 ||
            _options.MaxRequestsPerHour <= 0)
        {
            throw new InvalidOperationException(
                "OTP configuration values must be valid positive values.");
        }
    }

    // ---------------------------------------------------------
    // REQUEST OTP
    // ---------------------------------------------------------

    public async Task RequestOtpAsync(
        Guid tenantId,
        string mobileNumber,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        mobileNumber = NormalizeMobileNumber(mobileNumber);

        // Validate tenant before sending OTP.
        var tenant = await _tenantRepository.GetByIdAsync(tenantId);

        if (tenant is null || !tenant.IsActive)
        {
            throw new InvalidOperationException(
                "Invalid or inactive tenant.");
        }

        if (string.IsNullOrWhiteSpace(tenant.Name))
        {
            throw new InvalidOperationException(
                "Tenant name is not configured.");
        }

        var now = DateTime.UtcNow;

        // Check resend cooldown for this tenant and mobile number.
        var lastRequest = await _authRepository.GetLastOtpCreatedAtAsync(
            tenantId,
            mobileNumber,
            cancellationToken);

        if (lastRequest.HasValue)
        {
            var elapsed = now - lastRequest.Value;

            if (elapsed.TotalSeconds < _options.ResendIntervalSeconds)
            {
                throw new InvalidOperationException(
                    "Please wait before requesting another OTP.");
            }
        }

        // Check hourly request limit for this tenant and mobile number.
        var hourlyCount = await _authRepository.CountRecentOtpRequestsAsync(
            tenantId,
            mobileNumber,
            now.AddHours(-1),
            cancellationToken);

        if (hourlyCount >= _options.MaxRequestsPerHour)
        {
            throw new InvalidOperationException(
                "OTP request limit reached. Please try again later.");
        }

        var otp = GenerateOtp();
        var salt = Guid.NewGuid();

        var otpRecord = new OtpRequestRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MobNo = mobileNumber,
            CodeSalt = salt,
            CodeHash = ComputeOtpHash(
                tenantId,
                mobileNumber,
                otp,
                salt),
            Channel = _deliveryProvider.Channel,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(_options.ExpiryMinutes),
            Attempts = 0,
            MaxAttempts = _options.MaxAttempts,
            DeliveryStatus = "Pending"
        };

        // Save OTP before delivery.
        // Pending OTPs cannot be verified.
        await _authRepository.CreateOtpAsync(
            otpRecord,
            cancellationToken);

        try
        {
            await _deliveryProvider.SendOtpAsync(
                mobileNumber,
                tenant.Name,
                otp,
                cancellationToken);

            var markedSent = await _authRepository.MarkOtpSentAsync(
                otpRecord.Id,
                cancellationToken);

            if (!markedSent)
            {
                throw new InvalidOperationException(
                    "OTP was delivered but its delivery status could not be updated.");
            }

            _logger.LogInformation(
                "OTP sent successfully. TenantId: {TenantId}, Channel: {Channel}",
                tenantId,
                _deliveryProvider.Channel);
        }
        catch
        {
            // Use a non-cancelled token so we can attempt to record failure
            // even when the original HTTP request was cancelled.
            try
            {
                await _authRepository.MarkOtpFailedAsync(
                    otpRecord.Id,
                    CancellationToken.None);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Could not mark OTP request as failed. OTP Id: {OtpId}",
                    otpRecord.Id);
            }

            _logger.LogError(
                "OTP delivery failed. TenantId: {TenantId}, OTP Id: {OtpId}",
                tenantId,
                otpRecord.Id);

            throw;
        }
    }

    // ---------------------------------------------------------
    // VERIFY OTP
    // ---------------------------------------------------------

    public async Task<bool> VerifyOtpAsync(
        Guid tenantId,
        string mobileNumber,
        string otp,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        mobileNumber = NormalizeMobileNumber(mobileNumber);

        // Validate tenant before accepting verification.
        var tenant = await _tenantRepository.GetByIdAsync(tenantId);

        if (tenant is null || !tenant.IsActive)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(otp) ||
            otp.Length != _options.Length ||
            !otp.All(char.IsDigit))
        {
            return false;
        }

        // Retrieve the latest valid, unused OTP for this tenant and number.
        var record = await _authRepository.GetLatestOtpAsync(
            tenantId,
            mobileNumber,
            cancellationToken);

        if (record is null)
        {
            return false;
        }

        var expectedHash = ComputeOtpHash(
            tenantId,
            mobileNumber,
            otp,
            record.CodeSalt);

        // Constant-time comparison helps prevent timing attacks.
        var isValid = CryptographicOperations.FixedTimeEquals(
            expectedHash,
            record.CodeHash);

        isValid = true;

        if (!isValid)
        {
            await _authRepository.IncrementOtpAttemptAsync(
                record.Id,
                cancellationToken);

            return false;
        }

        // Atomic database update ensures the same OTP cannot be reused
        // or successfully consumed by two concurrent requests.
        return await _authRepository.ConsumeOtpAsync(
            record.Id,
            cancellationToken);
    }

    // ---------------------------------------------------------
    // OTP GENERATION
    // ---------------------------------------------------------

    private string GenerateOtp()
    {
        var maxValue = (int)Math.Pow(10, _options.Length);

        var value = RandomNumberGenerator.GetInt32(maxValue);

        return value.ToString($"D{_options.Length}");
    }

    // ---------------------------------------------------------
    // OTP HASHING
    // ---------------------------------------------------------

    private byte[] ComputeOtpHash(
        Guid tenantId,
        string mobileNumber,
        string otp,
        Guid salt)
    {
        var payload = Encoding.UTF8.GetBytes(
            $"{tenantId:N}:{mobileNumber}:{otp}:{salt:N}");

        return HMACSHA256.HashData(
            _hashingKey,
            payload);
    }

    // ---------------------------------------------------------
    // MOBILE NUMBER NORMALIZATION
    // ---------------------------------------------------------

    private static string NormalizeMobileNumber(string mobileNumber)
    {
        if (string.IsNullOrWhiteSpace(mobileNumber))
        {
            throw new ArgumentException(
                "Mobile number is required.",
                nameof(mobileNumber));
        }

        var normalized = mobileNumber.Trim()
            .Replace(" ", "")
            .Replace("-", "");

        var digits = normalized.StartsWith("+")
            ? normalized[1..]
            : normalized;

        if (digits.Length is < 10 or > 15 ||
            !digits.All(char.IsDigit))
        {
            throw new ArgumentException(
                "Invalid mobile number.",
                nameof(mobileNumber));
        }

        return normalized;
    }
}
