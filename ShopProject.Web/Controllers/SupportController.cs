using System.Security.Cryptography;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;
using ShopProject.Web.Hubs;
using ShopProject.Web.Services;

namespace ShopProject.Web.Controllers;

[Authorize]
public class SupportController : Controller
{
    private const int PageSize = 15;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SupportTicketReadService _readState;
    private readonly IHubContext<SupportTicketHub> _hub;

    public SupportController(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        SupportTicketReadService readState, IHubContext<SupportTicketHub> hub)
    {
        _db = db;
        _userManager = userManager;
        _readState = readState;
        _hub = hub;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int pageNumber = 1)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();
        pageNumber = Math.Max(1, pageNumber);
        var query = _db.SupportTickets.AsNoTracking().Where(t => t.CustomerUserId == userId);
        var totalItems = await query.CountAsync();
        pageNumber = Math.Min(pageNumber, Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize)));
        var projected = _readState.ProjectInbox(query, userId, recipientIsStaff: false);
        var tickets = await projected.OrderByDescending(t => t.UnreadCount > 0).ThenByDescending(t => t.UpdatedAt).ThenByDescending(t => t.Id)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize)
            .ToListAsync();

        ViewBag.Pagination = new PaginationInfo { PageNumber = pageNumber, PageSize = PageSize, TotalItems = totalItems };
        ViewBag.InboxFeedUrl = Url.Action(nameof(InboxFeed));
        return View(tickets);
    }

    [HttpGet]
    public async Task<IActionResult> InboxFeed(int pageNumber = 1)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();
        pageNumber = Math.Max(1, pageNumber);
        var query = _db.SupportTickets.AsNoTracking().Where(t => t.CustomerUserId == userId);
        var total = await query.CountAsync();
        pageNumber = Math.Min(pageNumber, Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)));
        var tickets = await _readState.ProjectInbox(query, userId, recipientIsStaff: false)
            .OrderByDescending(t => t.UnreadCount > 0).ThenByDescending(t => t.UpdatedAt).ThenByDescending(t => t.Id)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize).ToListAsync();
        return Json(new { tickets, pageNumber, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)) });
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateSupportTicketViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateSupportTicketViewModel input)
    {
        input.Subject = input.Subject?.Trim() ?? string.Empty;
        input.Message = input.Message?.Trim() ?? string.Empty;
        input.Category = SupportTicketCategories.All.FirstOrDefault(c => c.Equals(input.Category, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        input.Priority = SupportTicketPriorities.All.FirstOrDefault(p => p.Equals(input.Priority, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        if (input.Category.Length == 0) ModelState.AddModelError(nameof(input.Category), "Choose a valid support category.");
        if (input.Priority.Length == 0) ModelState.AddModelError(nameof(input.Priority), "Choose a valid priority.");
        if (!ModelState.IsValid) return View(input);

        var userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();
        var now = DateTime.UtcNow;
        var ticket = new SupportTicket
        {
            TicketNumber = $"SP-{now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(16))}",
            CustomerUserId = userId,
            Subject = input.Subject,
            Category = input.Category,
            Priority = input.Priority,
            Status = SupportTicketStatuses.Open,
            CreatedAt = now,
            UpdatedAt = now
        };
        ticket.Messages.Add(new SupportTicketMessage
        {
            SenderUserId = userId,
            Body = input.Message,
            IsStaff = false,
            CreatedAt = now
        });
        _db.SupportTickets.Add(ticket);
        await _db.SaveChangesAsync();
        try
        {
            await _hub.Clients.Group(SupportTicketHub.InboxGroup(null)).SendAsync("InboxChanged", new { ticketId = ticket.Id });
        }
        catch { /* admin inbox refreshes from its HTTP snapshot */ }
        TempData["SupportSuccess"] = $"Ticket {ticket.TicketNumber} was created.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();
        var ownsTicket = await _db.SupportTickets.AsNoTracking().AnyAsync(t => t.Id == id && t.CustomerUserId == userId);
        if (!ownsTicket) return NotFound();
        var ticket = await _db.SupportTickets.AsNoTracking()
            .Where(t => t.Id == id && t.CustomerUserId == userId)
            .Select(t => new SupportTicketDetailsViewModel
            {
                Id = t.Id,
                TicketNumber = t.TicketNumber,
                Subject = t.Subject,
                Category = t.Category,
                Priority = t.Priority,
                Status = t.Status,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                CanReply = t.Status != SupportTicketStatuses.Resolved
            }).FirstOrDefaultAsync();
        if (ticket is null) return NotFound();
        var messages = await _db.SupportTicketMessages.AsNoTracking().Where(m => m.SupportTicketId == id)
            .OrderByDescending(m => m.Id).Take(100)
            .Select(m => new SupportTicketMessageViewModel
            {
                SenderLabel = m.IsStaff ? "ShopProject Support" : "You", Id = m.Id, IsStaff = m.IsStaff,
                Body = m.Body, CreatedAt = m.CreatedAt,
                IsUnread = m.IsStaff && !_db.SupportTicketMessageReadStates.Any(r => r.SupportTicketMessageId == m.Id && r.UserId == userId),
                Attachments = m.Attachments.Select(a => new SupportTicketAttachmentViewModel { Id = a.Id, DisplayName = a.DisplayName, ContentType = a.ContentType }).ToList()
            }).ToListAsync();
        messages.Reverse();
        ticket = new SupportTicketDetailsViewModel
        {
            Id = ticket.Id, TicketNumber = ticket.TicketNumber, Subject = ticket.Subject, Category = ticket.Category,
            Priority = ticket.Priority, Status = ticket.Status, CreatedAt = ticket.CreatedAt, UpdatedAt = ticket.UpdatedAt,
            CanReply = ticket.CanReply, Messages = messages
        };
        return View(ticket);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(ReplySupportTicketViewModel input)
    {
        input.Message = input.Message?.Trim() ?? string.Empty;
        if (!ModelState.IsValid)
        {
            TempData["SupportError"] = "Your reply must contain 1 to 5,000 characters.";
            return RedirectToAction(nameof(Details), new { id = input.TicketId });
        }

        var userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == input.TicketId && t.CustomerUserId == userId);
        if (ticket is null) return NotFound();
        if (ticket.Status == SupportTicketStatuses.Resolved)
        {
            TempData["SupportError"] = "Resolved tickets cannot receive replies. Create a new ticket if you still need help.";
            return RedirectToAction(nameof(Details), new { id = ticket.Id });
        }

        var now = DateTime.UtcNow;
        var reply = new SupportTicketMessage
        {
            SupportTicketId = ticket.Id,
            SenderUserId = userId,
            Body = input.Message,
            IsStaff = false,
            CreatedAt = now
        };
        _db.SupportTicketMessages.Add(reply);
        ticket.Status = SupportTicketStatuses.Open;
        ticket.UpdatedAt = now;
        await _db.SaveChangesAsync();
        var payload = new { id = reply.Id, sender = "You", isStaff = false, body = reply.Body, createdAt = reply.CreatedAt, attachments = Array.Empty<object>() };
        try { await _hub.Clients.Group(SupportTicketHub.Group(ticket.Id)).SendAsync("MessageReceived", payload); } catch { }
        try { await _hub.Clients.Group(SupportTicketHub.Group(ticket.Id)).SendAsync("TicketUpdated", new { status = ticket.Status, priority = ticket.Priority, updatedAt = ticket.UpdatedAt }); } catch { }
        try
        {
            await _hub.Clients.Group(SupportTicketHub.InboxGroup(null)).SendAsync("InboxChanged", new { ticketId = ticket.Id });
            await _hub.Clients.Group(SupportTicketHub.InboxGroup(userId)).SendAsync("InboxChanged", new { ticketId = ticket.Id });
        }
        catch { }
        TempData["SupportSuccess"] = "Your reply was sent.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }
}
