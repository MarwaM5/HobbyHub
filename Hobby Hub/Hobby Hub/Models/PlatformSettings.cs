namespace Hobby_Hub.Models
{
    public class PlatformSettings
    {
        public byte SettingsId { get; set; }
        public string SiteName { get; set; } = string.Empty;
        public string Tagline { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public string WhatsAppNumber { get; set; } = string.Empty;
        public string PrimaryColor { get; set; } = string.Empty;
        public string SecondaryColor { get; set; } = string.Empty;
        public string BackgroundColor { get; set; } = string.Empty;
        public string TextColor { get; set; } = string.Empty;
        public string SuccessColor { get; set; } = string.Empty;
        public string WarningColor { get; set; } = string.Empty;
        public string ErrorColor { get; set; } = string.Empty;
        public string InfoColor { get; set; } = string.Empty;
        public decimal DefaultCommissionPercent { get; set; }
        public long FreeListingDailyFils { get; set; }
        public long HomepageDailyFils { get; set; }
        public long DiscoveryRevision { get; set; }
        public int? UpdatedByUserId { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? ReceivingAccountName { get; set; }
        public string? ReceivingMethod { get; set; }
        public string? ReceivingProvider { get; set; }
        public string? ReceivingAccountNumber { get; set; }
    }
}
