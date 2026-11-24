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

public class ShopBotConversationDetailsViewModel
{
    public int Id { get; set; }
    public string? UserId { get; set; }
    public string? UserEmail { get; set; }
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public string AnonymousKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? ActiveModel { get; set; }
    public List<ShopBotMessageItemViewModel> Messages { get; set; } = new();

    public int TotalMessages => Messages.Count;
    public int UserMessagesCount => Messages.Count(m => string.Equals(m.Role, "user", StringComparison.OrdinalIgnoreCase));
    public int BotMessagesCount => Messages.Count(m => string.Equals(m.Role, "assistant", StringComparison.OrdinalIgnoreCase));
    public int OtherMessagesCount => Messages.Count(m => !string.Equals(m.Role, "user", StringComparison.OrdinalIgnoreCase) && !string.Equals(m.Role, "assistant", StringComparison.OrdinalIgnoreCase));
    public TimeSpan Duration => UpdatedAt >= CreatedAt ? UpdatedAt - CreatedAt : TimeSpan.Zero;
    public bool IsRegisteredUser => !string.IsNullOrWhiteSpace(UserId);
    public bool IsCustomer => IsRegisteredUser && !IsAdmin;
    public bool IsAdmin => string.Equals(UserRole, "Admin", StringComparison.OrdinalIgnoreCase);
    public string RoleDisplay => !IsRegisteredUser ? "Guest Visitor" : (IsAdmin ? "Administrator" : (UserRole ?? "Customer"));
    public string RoleBadgeText => !IsRegisteredUser ? "Visitor" : (IsAdmin ? "Admin" : (UserRole ?? "Customer"));
    public string DisplayUser => !string.IsNullOrWhiteSpace(UserEmail) 
        ? UserEmail 
        : (!string.IsNullOrWhiteSpace(UserName) 
            ? UserName 
            : (IsRegisteredUser ? $"User ({UserId})" : "Anonymous Visitor"));
}

public class ShopBotMessageItemViewModel
{
    public int Id { get; set; }
    public string Role { get; set; } = "user";
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsUser => string.Equals(Role, "user", StringComparison.OrdinalIgnoreCase);
    public bool IsAssistant => string.Equals(Role, "assistant", StringComparison.OrdinalIgnoreCase);
    public bool IsSystem => !IsUser && !IsAssistant;
}

public class ShopBotConversationListItemViewModel
{
    public int Id { get; set; }
    public string? UserId { get; set; }
    public string? UserEmail { get; set; }
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int MessageCount { get; set; }
    public bool IsRegisteredUser => !string.IsNullOrWhiteSpace(UserId);
    public bool IsAdmin => string.Equals(UserRole, "Admin", StringComparison.OrdinalIgnoreCase);
    public string RoleDisplay => !IsRegisteredUser ? "Guest" : (IsAdmin ? "Admin" : (UserRole ?? "Customer"));
    public string DisplayUser => !string.IsNullOrWhiteSpace(UserEmail) 
        ? UserEmail 
        : (!string.IsNullOrWhiteSpace(UserName) 
            ? UserName 
            : (IsRegisteredUser ? "Signed-in User" : "Anonymous Visitor"));
}
