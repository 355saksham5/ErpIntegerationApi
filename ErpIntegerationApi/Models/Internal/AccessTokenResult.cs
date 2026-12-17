namespace ErpIntegerationApi.Models.Internal;

public sealed record AccessTokenResult(
    string Token,
    DateTime ExpiresAtUtc);