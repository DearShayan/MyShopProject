using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Hubs;
using ShopProject.Web.Models;
using ShopProject.Web.Services;

namespace ShopProject.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class SupportTicketsController : Controller
{
    private const int PageSize = 20;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IHubContext<SupportTicketHub> _hub;
    private readonly SupportTicketReadService _readState;

    public SupportTicketsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        IHubContext<SupportTicketHub> hub, SupportTicketReadService readState)
    {
        _db = db; _userManager = userManager; _hub = hub; _readState = readState;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? status, string? category, string? priority,
        string? sort, bool unreadOnly = false, int pageNumber = 1, int? ticketId = null)
    {
        var adminId = _userManager.GetUserId(User);
        if (adminId is null) return Forbid();
        var state = Normalize(search, status, category, priority, sort, pageNumber, unreadOnly);
        var query = FilterTickets(state.search, state.status, state.category, state.priority);
        var projected = _readState.ProjectInbox(query, adminId, recipientIsStaff: true);
        if (state.unreadOnly) projected = projected.Where(t => t.UnreadCount > 0);
        var totalItems = await projected.CountAsync();
        var pageCount = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var page = Math.Min(state.page, pageCount);
        var tickets = await OrderTickets(projected, state.sort)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

        SupportTicketDetailsViewModel? selected = null;
        if (ticketId.HasValue)
        {
            selected = await LoadDetails(ticketId.Value, adminId);
            if (selected is null) return NotFound();
        }

        var model = new AdminSupportTicketsViewModel
        {
            Tickets = tickets, SelectedTicket = selected, Search = state.search, Status = state.status,
            Category = state.category, Priority = state.priority, Sort = state.sort, UnreadOnly = state.unreadOnly,
            Pagination = new PaginationInfo { PageNumber = page, PageSize = PageSize, TotalItems = totalItems }
        };
        SetFilterOptions();
        ViewBag.InboxFeedUrl = Url.Action(nameof(InboxFeed));
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> InboxFeed(string? search, string? status, string? category, string? priority,
        string? sort, bool unreadOnly = false, int pageNumber = 1)
    {
        var adminId = _userManager.GetUserId(User);
        if (adminId is null) return Forbid();
        var state = Normalize(search, status, category, priority, sort, pageNumber, unreadOnly);
        var projected = _readState.ProjectInbox(FilterTickets(state.search, state.status, state.category, state.priority), adminId, true);
        if (state.unreadOnly) projected = projected.Where(t => t.UnreadCount > 0);
        var total = await projected.CountAsync();
        var page = Math.Min(state.page, Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)));
        var tickets = await OrderTickets(projected, state.sort).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        return Json(new { tickets, pageNumber = page, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)) });
    }

    [HttpGet]
    public IActionResult Details(int id, string? search, string? status, string? category, string? priority, string? sort, bool unreadOnly = false, int pageNumber = 1) =>
        RedirectToAction(nameof(Index), new { ticketId = id, search, status, category, priority, sort, unreadOnly, pageNumber });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int ticketId, string? message, string? search, string? status, string? category, string? priority, string? sort, int pageNumber = 1)
    {
        message = message?.Trim();
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket is null) return NotFound();
        if (string.IsNullOrWhiteSpace(message) || message.Length > 5000)
        {
            TempData["AdminError"] = "A reply must contain 1 to 5,000 characters.";
            return InboxRedirect(ticketId, search, status, category, priority, sort, pageNumber);
        }
        var staffId = _userManager.GetUserId(User);
        if (staffId is null) return Forbid();
        var now = DateTime.UtcNow;
        var reply = new SupportTicketMessage { SupportTicketId = ticketId, SenderUserId = staffId, Body = message, IsStaff = true, CreatedAt = now };
        _db.SupportTicketMessages.Add(reply);
        ticket.Status = SupportTicketStatuses.WaitingForCustomer; ticket.UpdatedAt = now;
        await _db.SaveChangesAsync();
        var payload = new { id = reply.Id, sender = "ShopProject Support", isStaff = true, body = reply.Body, createdAt = now, attachments = Array.Empty<object>() };
        try { await _hub.Clients.Group(SupportTicketHub.Group(ticket.Id)).SendAsync("MessageReceived", payload); } catch { }
        try { await _hub.Clients.Group(SupportTicketHub.Group(ticket.Id)).SendAsync("TicketUpdated", new { status = ticket.Status, priority = ticket.Priority, updatedAt = ticket.UpdatedAt }); } catch { }
        await NotifyInboxChanged(ticket.Id, ticket.CustomerUserId);
        TempData["AdminSuccess"] = "Reply sent to the ticket conversation.";
        return InboxRedirect(ticketId, search, status, category, priority, sort, pageNumber);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int ticketId, string? status, string? priority, string? search,
        string? returnStatus, string? category, string? sort, string? returnPriority, bool unreadOnly = false, int pageNumber = 1)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket is null) return NotFound();
        var newStatus = SupportTicketStatuses.All.FirstOrDefault(s => s.Equals(status, StringComparison.OrdinalIgnoreCase));
        var newPriority = SupportTicketPriorities.All.FirstOrDefault(p => p.Equals(priority, StringComparison.OrdinalIgnoreCase));
        if (newStatus is null || newPriority is null)
        {
            TempData["AdminError"] = "Choose a valid ticket status and priority.";
            return InboxRedirect(ticketId, search, returnStatus, category, returnPriority, sort, pageNumber, unreadOnly);
        }
        ticket.Status = newStatus; ticket.Priority = newPriority; ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        try { await _hub.Clients.Group(SupportTicketHub.Group(ticket.Id)).SendAsync("TicketUpdated", new { status = ticket.Status, priority = ticket.Priority, updatedAt = ticket.UpdatedAt }); } catch { }
        await NotifyInboxChanged(ticket.Id, ticket.CustomerUserId);
        TempData["AdminSuccess"] = "Ticket status and priority updated.";
        return InboxRedirect(ticketId, search, returnStatus, category, returnPriority, sort, pageNumber, unreadOnly);
    }

    private IQueryable<SupportTicket> FilterTickets(string? search, string? status, string? category, string? priority)
    {
        var query = _db.SupportTickets.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t => t.TicketNumber.Contains(search) || t.Subject.Contains(search) ||
                (t.Customer != null && ((t.Customer.Email != null && t.Customer.Email.Contains(search)) ||
                    (t.Customer.UserName != null && t.Customer.UserName.Contains(search)))));
        if (status is not null) query = query.Where(t => t.Status == status);
        if (category is not null) query = query.Where(t => t.Category == category);
        if (priority is not null) query = query.Where(t => t.Priority == priority);
        return query;
    }

    private static IOrderedQueryable<SupportTicketListItemViewModel> OrderTickets(IQueryable<SupportTicketListItemViewModel> query, string sort)
    {
        var unread = query.OrderByDescending(t => t.UnreadCount > 0);
        return sort switch
        {
            "oldest" => unread.ThenBy(t => t.UpdatedAt).ThenBy(t => t.Id),
            "priority" => unread.ThenByDescending(t => t.Priority == SupportTicketPriorities.High).ThenByDescending(t => t.UpdatedAt).ThenByDescending(t => t.Id),
            _ => unread.ThenByDescending(t => t.UpdatedAt).ThenByDescending(t => t.Id)
        };
    }

    private async Task<SupportTicketDetailsViewModel?> LoadDetails(int id, string adminId)
    {
        var ticket = await _db.SupportTickets.AsNoTracking().Where(t => t.Id == id)
            .Select(t => new SupportTicketDetailsViewModel
            {
                Id = t.Id, TicketNumber = t.TicketNumber, Subject = t.Subject, Category = t.Category,
                Priority = t.Priority, Status = t.Status, CreatedAt = t.CreatedAt, UpdatedAt = t.UpdatedAt,
                CustomerEmail = t.Customer == null ? null : t.Customer.Email, CustomerName = t.Customer == null ? null : t.Customer.UserName,
                CanReply = t.Status != SupportTicketStatuses.Resolved
            }).FirstOrDefaultAsync();
        if (ticket is null) return null;
        var messages = await _db.SupportTicketMessages.AsNoTracking().Where(m => m.SupportTicketId == id)
            .OrderByDescending(m => m.Id).Take(100)
            .Select(m => new SupportTicketMessageViewModel
            {
                SenderLabel = m.IsStaff ? "Support staff" : "Customer", Id = m.Id, IsStaff = m.IsStaff,
                Body = m.Body, CreatedAt = m.CreatedAt,
                IsUnread = !m.IsStaff && !_db.SupportTicketMessageReadStates.Any(r => r.SupportTicketMessageId == m.Id && r.UserId == adminId),
                Attachments = m.Attachments.Select(a => new SupportTicketAttachmentViewModel { Id = a.Id, DisplayName = a.DisplayName, ContentType = a.ContentType }).ToList()
            }).ToListAsync();
        messages.Reverse();
        return new SupportTicketDetailsViewModel
        {
            Id = ticket.Id, TicketNumber = ticket.TicketNumber, Subject = ticket.Subject, Category = ticket.Category,
            Priority = ticket.Priority, Status = ticket.Status, CreatedAt = ticket.CreatedAt, UpdatedAt = ticket.UpdatedAt,
            CustomerEmail = ticket.CustomerEmail, CustomerName = ticket.CustomerName, CanReply = ticket.CanReply, Messages = messages
        };
    }

    private async Task NotifyInboxChanged(int ticketId, string? customerId = null)
    {
        try
        {
            await _hub.Clients.Group(SupportTicketHub.InboxGroup(null)).SendAsync("InboxChanged", new { ticketId });
            if (customerId is not null) await _hub.Clients.Group(SupportTicketHub.InboxGroup(customerId)).SendAsync("InboxChanged", new { ticketId });
        }
        catch { /* inboxes recover from the server snapshot */ }
    }

    private void SetFilterOptions()
    {
        ViewBag.Statuses = SupportTicketStatuses.All; ViewBag.Categories = SupportTicketCategories.All;
        ViewBag.Priorities = SupportTicketPriorities.All;
    }

    private IActionResult InboxRedirect(int ticketId, string? search, string? status, string? category, string? priority, string? sort, int page, bool unreadOnly = false) =>
        RedirectToAction(nameof(Index), new { ticketId, search, status, category, priority, sort, pageNumber = page, unreadOnly });

    private static (string? search, string? status, string? category, string? priority, string sort, int page, bool unreadOnly)
        Normalize(string? search, string? status, string? category, string? priority, string? sort, int page, bool unreadOnly) =>
        (search?.Trim(), SupportTicketStatuses.All.FirstOrDefault(s => s.Equals(status, StringComparison.OrdinalIgnoreCase)),
            SupportTicketCategories.All.FirstOrDefault(c => c.Equals(category, StringComparison.OrdinalIgnoreCase)),
            SupportTicketPriorities.All.FirstOrDefault(p => p.Equals(priority, StringComparison.OrdinalIgnoreCase)),
            sort is "oldest" or "priority" ? sort : "updated", Math.Max(1, page), unreadOnly);
}
