using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ErpIntegerationApi.Models.Configuration;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ErpIntegerationApi.Infrastructure.Authentication;

public sealed class JwtTokenGenerator
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _signingCredentials;

    public JwtTokenGenerator(
        IOptions<AuthenticationOptions> authenticationOptions)
    {
        _options = authenticationOptions.Value.Jwt;

        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "JWT authentication is disabled in configuration.");
        }

        if (string.IsNullOrWhiteSpace(_options.Issuer) ||
            string.IsNullOrWhiteSpace(_options.Audience))
        {
            throw new InvalidOperationException(
                "JWT issuer and audience must be configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.Secret) ||
            Encoding.UTF8.GetByteCount(_options.Secret) < 32)
        {
            throw new InvalidOperationException(
                "JWT secret must contain at least 32 UTF-8 bytes.");
        }

        if (_options.AccessTokenExpiryMinutes <= 0)
        {
            throw new InvalidOperationException(
                "JWT expiry must be greater than zero.");
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_options.Secret));

        _signingCredentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);
    }

    public AccessTokenResult Generate(
        User user,
        TenantUser tenantUser,
        string deviceId)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(tenantUser);

        if (string.IsNullOrWhiteSpace(user.MobNo))
            throw new ArgumentException("User mobile number is required.");

        if (string.IsNullOrWhiteSpace(deviceId))
            throw new ArgumentException("Device ID is required.");

        if (tenantUser.UserId != user.MobNo)
        {
            throw new InvalidOperationException(
                "Tenant membership does not belong to the specified user.");
        }

        var now = DateTime.UtcNow;

        var expiresAtUtc = now.AddMinutes(
            _options.AccessTokenExpiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.MobNo),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),

            new("name", user.Name ?? string.Empty),
            new("tenant_id", tenantUser.TenantId.ToString()),
            new("tenant_user_id", tenantUser.Id.ToString()),
            new("device_id", deviceId),

            new("role", tenantUser.UserType.ToString()),
            new("user_type", ((int)tenantUser.UserType).ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAtUtc,
            signingCredentials: _signingCredentials);

        var tokenString = new JwtSecurityTokenHandler()
            .WriteToken(token);

        return new AccessTokenResult(
            tokenString,
            expiresAtUtc);
    }
}
