using System.ComponentModel.DataAnnotations;

namespace ShopProject.Web.Models;

public class CreateSupportTicketViewModel
{
    [Required, StringLength(160, MinimumLength = 5)]
    [Display(Name = "Subject")]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Category")]
    public string Category { get; set; } = "Other";

    [Required]
    [Display(Name = "Priority")]
    public string Priority { get; set; } = SupportTicketPriorities.Normal;

    [Required, StringLength(5000, MinimumLength = 10)]
    [Display(Name = "How can we help?")]
    public string Message { get; set; } = string.Empty;
}

public class ReplySupportTicketViewModel
{
    public int TicketId { get; set; }

    [Required, StringLength(5000)]
    [Display(Name = "Reply")]
    public string Message { get; set; } = string.Empty;
}

public class SupportTicketListItemViewModel
{
    public int Id { get; init; }
    public string TicketNumber { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public int MessageCount { get; init; }
    public string? CustomerEmail { get; init; }
    public string? CustomerName { get; init; }
    public int UnreadCount { get; init; }
    public string LatestMessagePreview { get; init; } = string.Empty;
}

public class SupportTicketMessageViewModel
{
    public int Id { get; init; }
    public string SenderLabel { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public bool IsStaff { get; init; }
    public bool IsUnread { get; init; }
    public IReadOnlyList<SupportTicketAttachmentViewModel> Attachments { get; init; } = Array.Empty<SupportTicketAttachmentViewModel>();
}
public class SupportTicketAttachmentViewModel { public int Id { get; init; } public string DisplayName { get; init; } = "Image"; public string ContentType { get; init; } = "image/jpeg"; }

public class SupportTicketDetailsViewModel
{
    public int Id { get; init; }
    public string TicketNumber { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public string? CustomerEmail { get; init; }
    public string? CustomerName { get; init; }
    public bool CanReply { get; init; }
    public IReadOnlyList<SupportTicketMessageViewModel> Messages { get; init; } = Array.Empty<SupportTicketMessageViewModel>();
}

public class AdminSupportTicketsViewModel
{
    public IReadOnlyList<SupportTicketListItemViewModel> Tickets { get; init; } = Array.Empty<SupportTicketListItemViewModel>();
    public string? Search { get; init; }
    public string? Status { get; init; }
    public string? Category { get; init; }
    public string? Priority { get; init; }
    public bool UnreadOnly { get; init; }
    public string Sort { get; init; } = "updated";
    public SupportTicketDetailsViewModel? SelectedTicket { get; init; }
    public PaginationInfo Pagination { get; init; } = new();
}
