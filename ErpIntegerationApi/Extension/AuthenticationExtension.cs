using Microsoft.IdentityModel.Tokens;
using System.Text;
using ErpIntegerationApi.Models.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace ErpIntegerationApi.Extension
{
    public static class AuthenticationExtension
    {
        public static IServiceCollection AddErpAuthentication(this IServiceCollection services,
        IConfiguration configuration)
        {
            var section = configuration.GetSection(
                AuthenticationOptions.SectionName);

            var authOptions = section.Get<AuthenticationOptions>()
                              ?? new AuthenticationOptions();

            services.AddOptions<AuthenticationOptions>()
                .Bind(section)
                .Validate(
                    options =>
                        options.Otp.Length is >= 4 and <= 8 &&
                        options.Otp.ExpiryMinutes > 0 &&
                        options.Otp.ResendIntervalSeconds >= 0 &&
                        options.Otp.MaxAttempts > 0 &&
                        options.Otp.MaxRequestsPerHour > 0,
                    "Invalid OTP configuration.")
                .Validate(
                    options =>
                        options.RefreshToken.ExpiryDays > 0 &&
                        options.RefreshToken.IdleExpiryDays > 0,
                    "Invalid refresh-token configuration.")
                .ValidateOnStart();

            var authenticationBuilder = services.AddAuthentication();

            services.AddAuthorization();

            if (!authOptions.Jwt.Enabled)
                return services;

            if (string.IsNullOrWhiteSpace(authOptions.Jwt.Issuer) ||
                string.IsNullOrWhiteSpace(authOptions.Jwt.Audience))
            {
                throw new InvalidOperationException(
                    "JWT Issuer and Audience must be configured.");
            }

            if (string.IsNullOrWhiteSpace(authOptions.Jwt.Secret) ||
                Encoding.UTF8.GetByteCount(authOptions.Jwt.Secret) < 32)
            {
                throw new InvalidOperationException(
                    "JWT secret must contain at least 32 UTF-8 bytes.");
            }

            var signingKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(authOptions.Jwt.Secret));

            authenticationBuilder.AddJwtBearer(
                JwtBearerDefaults.AuthenticationScheme,
                options =>
                {
                    options.MapInboundClaims = false;

                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = authOptions.Jwt.Issuer,

                            ValidateAudience = true,
                            ValidAudience = authOptions.Jwt.Audience,

                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = signingKey,

                            ValidateLifetime = true,
                            ClockSkew = TimeSpan.FromSeconds(
                                authOptions.Jwt.ClockSkewSeconds),

                            NameClaimType = "name",
                            RoleClaimType = "role"
                        };
                });

            return services;
        }
    }
}
