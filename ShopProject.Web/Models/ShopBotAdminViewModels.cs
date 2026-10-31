using System.ComponentModel.DataAnnotations;

namespace ShopProject.Web.Models;

public class ShopBotAdminSettingsViewModel
{
    public bool Enabled { get; set; }
    [Required, StringLength(100)] public string Model { get; set; } = "gpt-4o-mini";
    [Required] public string SuggestedQuestions { get; set; } = "";
    [Range(50, 4000)] public int MaxMessageLength { get; set; } = 1200;
    [Range(1, 60)] public int RateLimitPerMinute { get; set; } = 10;
    [Range(1, 3650)] public int AnonymousRetentionDays { get; set; } = 30;
    [Range(1, 3650)] public int AuthenticatedRetentionDays { get; set; } = 180;
    public bool ProviderConfigured { get; set; }
}
