using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Infrastructure.Authentication;

public sealed class RefreshTokenGenerator
{
    private const int TokenByteLength = 64;

    public RefreshTokenResult Generate()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(
            TokenByteLength);

        var token = Base64UrlEncoder.Encode(randomBytes);

        var hash = SHA256.HashData(randomBytes);

        return new RefreshTokenResult(token, hash);
    }

    public byte[] Hash(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException(
                "Refresh token is required.",
                nameof(token));
        }

        byte[] tokenBytes;

        try
        {
            tokenBytes = Base64UrlEncoder.DecodeBytes(token);
        }
        catch (FormatException)
        {
            throw new ArgumentException(
                "Invalid refresh token format.",
                nameof(token));
        }

        if (tokenBytes.Length != TokenByteLength)
        {
            throw new ArgumentException(
                "Invalid refresh token length.",
                nameof(token));
        }

        return SHA256.HashData(tokenBytes);
    }
}