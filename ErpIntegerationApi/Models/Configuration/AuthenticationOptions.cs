namespace ErpIntegerationApi.Models.Configuration
{
    public class AuthenticationOptions
    {
        public const string SectionName = "Authentication";

        public JwtOptions Jwt { get; set; } = new();
        public OtpOptions Otp { get; set; } = new();
        public RefreshTokenOptions RefreshToken { get; set; } = new();
        public WhatsappOptions WhatsApp { get; set; } = new();
    }
}
