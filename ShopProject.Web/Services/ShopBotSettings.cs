namespace ShopProject.Web.Services;

public class ShopBotSettings
{
    public bool Enabled { get; set; } = true;
    public string Model { get; set; } = "zai-org/GLM-5.3-Flash";
    public string BaseUrl { get; set; } = "https://inference.dahl.global/v1/chat/completions";
    public int MaxMessageLength { get; set; } = 1200;
    public int RateLimitPerMinute { get; set; } = 10;
    public int AnonymousRetentionDays { get; set; } = 30;
    public int AuthenticatedRetentionDays { get; set; } = 180;
    public string[] SuggestedQuestions { get; set; } = ["Help me choose a gaming PC", "What products are in stock?", "How does shipping work?"];
}
