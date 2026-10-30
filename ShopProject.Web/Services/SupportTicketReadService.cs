using System.Data;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Services;

public sealed class SupportTicketReadService(ApplicationDbContext db)
{
    public async Task MarkMessagesReadAsync(int ticketId, string userId, bool recipientIsStaff,
        IReadOnlyCollection<int> messageIds, CancellationToken cancellationToken = default)
    {
        var ids = messageIds.Where(id => id > 0).Distinct().Take(250).ToArray();
        if (ids.Length == 0) return;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var incoming = await db.SupportTicketMessages.AsNoTracking()
            .Where(m => m.SupportTicketId == ticketId && ids.Contains(m.Id) && m.IsStaff != recipientIsStaff)
            .Select(m => m.Id).ToListAsync(cancellationToken);
        if (incoming.Count == 0) { await transaction.CommitAsync(cancellationToken); return; }
        var alreadyRead = await db.SupportTicketMessageReadStates.AsNoTracking()
            .Where(r => r.UserId == userId && incoming.Contains(r.SupportTicketMessageId))
            .Select(r => r.SupportTicketMessageId).ToListAsync(cancellationToken);
        var alreadyReadSet = alreadyRead.ToHashSet();
        var now = DateTime.UtcNow;
        db.SupportTicketMessageReadStates.AddRange(incoming.Where(id => !alreadyReadSet.Contains(id))
            .Select(id => new SupportTicketMessageReadState { SupportTicketMessageId = id, UserId = userId, ReadAt = now }));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public IQueryable<SupportTicketListItemViewModel> ProjectInbox(IQueryable<SupportTicket> tickets, string userId, bool recipientIsStaff)
    {
        return tickets.Select(t => new SupportTicketListItemViewModel
        {
            Id = t.Id,
            TicketNumber = t.TicketNumber,
            Subject = t.Subject,
            Category = t.Category,
            Priority = t.Priority,
            Status = t.Status,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt,
            MessageCount = t.Messages.Count,
            CustomerEmail = t.Customer == null ? null : t.Customer.Email,
            CustomerName = t.Customer == null ? null : (t.Customer.UserName ?? t.Customer.Email),
            LatestMessagePreview = t.Messages.OrderByDescending(m => m.Id)
                .Select(m => m.Body != string.Empty ? m.Body : m.Attachments.Any() ? "Image attachment" : string.Empty)
                .FirstOrDefault() ?? string.Empty,
            UnreadCount = t.Messages.Count(m => m.IsStaff != recipientIsStaff &&
                !db.SupportTicketMessageReadStates.Any(r => r.SupportTicketMessageId == m.Id && r.UserId == userId))
        });
    }
}
