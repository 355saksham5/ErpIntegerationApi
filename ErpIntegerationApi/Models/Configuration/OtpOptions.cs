namespace ErpIntegerationApi.Models.Configuration
{
    public class OtpOptions
    {
        public int Length { get; set; } = 6;
        public int ExpiryMinutes { get; set; } = 5;
        public int ResendIntervalSeconds { get; set; } = 30;
        public int MaxAttempts { get; set; } = 5;
        public int MaxRequestsPerHour { get; set; } = 5;
        public string DeliveryProvider { get; set; } = string.Empty;
        public string HashingSecret { get; set; } = string.Empty;
    }
}
