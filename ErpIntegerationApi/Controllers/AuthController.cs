using ErpIntegerationApi.Business.Authentication;
using ErpIntegerationApi.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegerationApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[ProducesErrorResponseType(typeof(ProblemDetails))]
[AllowAnonymous]
public sealed class AuthController : ControllerBase
{
    private const string RefreshCookieName = "pt_refresh_token";
    private const string AuthCookiePath = "/api/v1/Auth";

    private readonly IAuthService _authService;
    private readonly ITokenService _tokenService;

    public AuthController(
        IAuthService authService,
        ITokenService tokenService,
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _tokenService = tokenService;
    }

    // ---------------------------------------------------------
    // REQUEST OTP
    // POST: api/v1/Auth/request-otp
    // ---------------------------------------------------------

    [HttpPost("request-otp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestOtp(
        [FromBody] RequestOtpDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _authService.RequestOtpAsync(
                request.TenantId,
                request.MobileNumber,
                cancellationToken);

            return Ok(new
            {
                success = true,
                message = "OTP request processed successfully."
            });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                success = false,
                message = exception.Message
            });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new
            {
                success = false,
                message = exception.Message
            });
        }
    }

    // ---------------------------------------------------------
    // VERIFY OTP AND LOGIN
    // POST: api/v1/Auth/verify-otp
    // ---------------------------------------------------------

    [HttpPost("verify-otp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyOtp(
        [FromBody] VerifyOtpDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _authService.VerifyOtpAndLoginAsync(
                request.TenantId,
                request.MobileNumber,
                request.Name,
                request.Otp,
                request.DeviceId,
                request.DeviceName,
                request.Platform,
                cancellationToken);

            if (result is null)
            {
                ClearRefreshCookie();

                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid or expired OTP."
                });
            }

            SetRefreshCookie(
                result.RefreshToken,
                result.RefreshTokenExpiresAtUtc);

            Response.Headers.CacheControl = "no-store";

            return Ok(new
            {
                success = true,
                message = "Login successful.",
                data = new
                {
                    result.AccessToken,
                    result.AccessTokenExpiresAtUtc,
                    result.DeviceId,
                    result.TenantId
                }
            });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                success = false,
                message = exception.Message
            });
        }
        catch (UnauthorizedAccessException exception)
        {
            return Unauthorized(new
            {
                success = false,
                message = exception.Message
            });
        }
    }

    // ---------------------------------------------------------
    // REFRESH SESSION
    // POST: api/v1/Auth/refresh
    // ---------------------------------------------------------

    [HttpPost("refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenDto request,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        if (!Request.Cookies.TryGetValue(
                RefreshCookieName,
                out var refreshToken) ||
            string.IsNullOrWhiteSpace(refreshToken))
        {
            ClearRefreshCookie();

            return Unauthorized(new
            {
                success = false,
                message = "Refresh session is unavailable. Please log in again."
            });
        }

        var result = await _tokenService.RefreshSessionAsync(
            refreshToken,
            request.TenantId,
            cancellationToken);

        if (result is null)
        {
            ClearRefreshCookie();

            return Unauthorized(new
            {
                success = false,
                message = "Refresh token is invalid, expired, revoked, or belongs to another tenant."
            });
        }

        // Rotate the refresh token cookie.
        SetRefreshCookie(
            result.RefreshToken,
            result.RefreshTokenExpiresAtUtc);

        return Ok(new
        {
            success = true,
            message = "Session refreshed successfully.",
            data = new
            {
                result.AccessToken,
                result.AccessTokenExpiresAtUtc,
                result.DeviceId,
                result.TenantId
            }
        });
    }

    // ---------------------------------------------------------
    // LOGOUT
    // POST: api/v1/Auth/logout
    // ---------------------------------------------------------

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Logout()
    {
        ClearRefreshCookie();

        return Ok(new
        {
            success = true,
            message = "Refresh cookie cleared."
        });
    }

    // ---------------------------------------------------------
    // COOKIE HELPERS
    // ---------------------------------------------------------

    private void SetRefreshCookie(
        string refreshToken,
        DateTime expiresAtUtc)
    {
        var expiry = new DateTimeOffset(
            DateTime.SpecifyKind(
                expiresAtUtc,
                DateTimeKind.Utc));

        Response.Cookies.Append(
            RefreshCookieName,
            refreshToken,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = AuthCookiePath,
                Expires = expiry,
                IsEssential = true
            });
    }

    private void ClearRefreshCookie()
    {
        Response.Cookies.Delete(
            RefreshCookieName,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = AuthCookiePath,
                IsEssential = true
            });
    }
}
