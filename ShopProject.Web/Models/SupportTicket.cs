using System.ComponentModel.DataAnnotations;
using ShopProject.Web.Data;

namespace ShopProject.Web.Models;

public static class SupportTicketStatuses
{
    public const string Open = "Open";
    public const string InProgress = "In Progress";
    public const string WaitingForCustomer = "Waiting for Customer";
    public const string Resolved = "Resolved";
    public static readonly string[] All = [Open, InProgress, WaitingForCustomer, Resolved];
}

public static class SupportTicketCategories
{
    public static readonly string[] All = ["Order", "Product", "Payment", "Account", "Other"];
}

public static class SupportTicketPriorities
{
    public const string Normal = "Normal";
    public const string High = "High";
    public static readonly string[] All = [Normal, High];
}

public class SupportTicket
{
    public int Id { get; set; }

    [Required, MaxLength(48)]
    public string TicketNumber { get; set; } = string.Empty;

    [Required]
    public string CustomerUserId { get; set; } = string.Empty;
    public ApplicationUser? Customer { get; set; }

    [Required, MaxLength(160)]
    public string Subject { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Category { get; set; } = "Other";

    [Required, MaxLength(20)]
    public string Priority { get; set; } = SupportTicketPriorities.Normal;

    [Required, MaxLength(30)]
    public string Status { get; set; } = SupportTicketStatuses.Open;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<SupportTicketMessage> Messages { get; set; } = new List<SupportTicketMessage>();
}

public class SupportTicketMessage
{
    public int Id { get; set; }

    public int SupportTicketId { get; set; }
    public SupportTicket? SupportTicket { get; set; }

    [Required]
    public string SenderUserId { get; set; } = string.Empty;
    public ApplicationUser? Sender { get; set; }

    [Required, MaxLength(5000)]
    public string Body { get; set; } = string.Empty;

    public bool IsStaff { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<SupportTicketAttachment> Attachments { get; set; } = new List<SupportTicketAttachment>();
}

/// <summary>A per-recipient receipt for one message the user has actually viewed.</summary>
public class SupportTicketMessageReadState
{
    public int SupportTicketMessageId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTime ReadAt { get; set; } = DateTime.UtcNow;
    public SupportTicketMessage? Message { get; set; }
}

public class SupportTicketAttachment
{
    public int Id { get; set; }
    public int SupportTicketMessageId { get; set; }
    public SupportTicketMessage? Message { get; set; }
    [Required, MaxLength(80)] public string StorageName { get; set; } = string.Empty;
    [Required, MaxLength(80)] public string ContentType { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string DisplayName { get; set; } = string.Empty;
    public long Length { get; set; }
}
