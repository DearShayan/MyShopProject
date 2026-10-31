using System.ComponentModel.DataAnnotations;

namespace ShopProject.Web.Models;

public class ShopBotAdminSettings
{
    public int Id { get; set; } = 1;
    public bool Enabled { get; set; } = true;
    [MaxLength(100)] public string Model { get; set; } = "gpt-4o-mini";
    [MaxLength(2000)] public string SuggestedQuestionsJson { get; set; } = "[]";
    public int MaxMessageLength { get; set; } = 1200;
    public int RateLimitPerMinute { get; set; } = 10;
    public int AnonymousRetentionDays { get; set; } = 30;
    public int AuthenticatedRetentionDays { get; set; } = 180;
}

public class ShopBotConversation
{
    public int Id { get; set; }
    [MaxLength(450)] public string? UserId { get; set; }
    [Required, MaxLength(64)] public string AnonymousKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<ShopBotMessage> Messages { get; set; } = new List<ShopBotMessage>();
}

public class ShopBotMessage
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public ShopBotConversation? Conversation { get; set; }
    [Required, MaxLength(20)] public string Role { get; set; } = "user";
    [Required, MaxLength(4000)] public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
