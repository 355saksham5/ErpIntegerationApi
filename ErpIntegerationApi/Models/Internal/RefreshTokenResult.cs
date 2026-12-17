namespace ErpIntegerationApi.Models.Internal;

public sealed record RefreshTokenResult(
    string Token,
    byte[] Hash);