namespace ErpIntegerationApi.Models.Configuration
{
    public class RefreshTokenOptions
    {
        public int ExpiryDays { get; set; } = 30;
        public int IdleExpiryDays { get; set; } = 30;
        public bool RotateOnUse { get; set; } = true;
    }
}
