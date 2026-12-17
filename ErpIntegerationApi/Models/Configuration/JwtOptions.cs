namespace ErpIntegerationApi.Models.Configuration
{
    public class JwtOptions
    {
        public bool Enabled { get; set; } = false;
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public string Secret { get; set; } = string.Empty;
        public int AccessTokenExpiryMinutes { get; set; } = 15;
        public int ClockSkewSeconds { get; set; } = 30;
    }
}
