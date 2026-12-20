using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Hubs;
using ShopProject.Web.Models;
using ShopProject.Web.Services;

namespace ShopProject.Web.Controllers;

[Authorize]
[Route("support/messages")]
public sealed class SupportMessagesController(ApplicationDbContext db, UserManager<ApplicationUser> users,
    IWebHostEnvironment env, IHubContext<SupportTicketHub> hub, SupportTicketReadService readState) : Controller
{
    private const int MaxBytes = 5 * 1024 * 1024;
    private const int MaxFiles = 4;
    private static string StorageRoot(IWebHostEnvironment e) => Path.Combine(e.ContentRootPath, "App_Data", "support-attachments");

    [HttpGet("{ticketId:int}")]
    public async Task<IActionResult> Since(int ticketId, int after = 0)
    {
        var ticket = await AuthorizedTicket(ticketId);
        if (ticket is null) return NotFound();
        var userId = users.GetUserId(User)!;
        var recipientIsStaff = User.IsInRole("Admin");
        var rows = await db.SupportTicketMessages.AsNoTracking().Where(m => m.SupportTicketId == ticketId && m.Id > after)
            .OrderBy(m => m.Id).Take(100).Select(m => new { id=m.Id, sender=m.IsStaff ? "ShopProject Support" : "Customer", isStaff=m.IsStaff, body=m.Body, createdAt=m.CreatedAt,
                isUnread=m.IsStaff != recipientIsStaff && !db.SupportTicketMessageReadStates.Any(r => r.SupportTicketMessageId == m.Id && r.UserId == userId),
                attachments=m.Attachments.Select(a => new { id=a.Id, name=a.DisplayName, type=a.ContentType }) }).ToListAsync();
        var messages = rows.Select(m => new { m.id, m.sender, m.isStaff, m.body, m.createdAt,
            m.isUnread,
            attachments=m.attachments.Select(a => new { a.id, a.name, a.type, url=Url.Action("Attachment", new { attachmentId=a.id }) }) });
        return Json(new { messages, status=ticket.Status, updatedAt=ticket.UpdatedAt });
    }

    [HttpGet("{ticketId:int}/history")]
    public async Task<IActionResult> History(int ticketId, int before = int.MaxValue, int take = 100)
    {
        if (await AuthorizedTicket(ticketId) is null) return NotFound();
        var userId = users.GetUserId(User)!;
        var recipientIsStaff = User.IsInRole("Admin");
        take = Math.Clamp(take, 1, 100);
        var older = db.SupportTicketMessages.AsNoTracking().Where(m => m.SupportTicketId == ticketId && m.Id < before);
        var rows = await older.OrderByDescending(m => m.Id).Take(take + 1)
            .Select(m => new { id=m.Id, sender=m.IsStaff ? "ShopProject Support" : "Customer", isStaff=m.IsStaff, body=m.Body, createdAt=m.CreatedAt,
                isUnread=m.IsStaff != recipientIsStaff && !db.SupportTicketMessageReadStates.Any(r => r.SupportTicketMessageId == m.Id && r.UserId == userId),
                attachments=m.Attachments.Select(a => new { id=a.Id, name=a.DisplayName, type=a.ContentType }) }).ToListAsync();
        var hasMore = rows.Count > take;
        if (hasMore) rows.RemoveAt(rows.Count - 1);
        var messages = rows.OrderBy(m => m.id).Select(m => new { m.id, m.sender, m.isStaff, m.body, m.createdAt,
            m.isUnread,
            attachments=m.attachments.Select(a => new { a.id, a.name, a.type, url=Url.Action("Attachment", new { attachmentId=a.id }) }) });
        return Json(new { messages, hasMore });
    }

    [HttpPost("{ticketId:int}/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int ticketId, [FromBody] int[] messageIds, CancellationToken cancellationToken)
    {
        var ticket = await AuthorizedTicket(ticketId);
        if (ticket is null) return NotFound();
        var userId = users.GetUserId(User)!;
        if (messageIds is null || messageIds.Length > 250) return BadRequest();
        await readState.MarkMessagesReadAsync(ticketId, userId, User.IsInRole("Admin"), messageIds, cancellationToken);
        await PublishInboxChanged(ticketId, ticket.CustomerUserId);
        return NoContent();
    }

    [HttpPost("{ticketId:int}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(22_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 22_000_000)]
    public async Task<IActionResult> Send(int ticketId, [FromForm] string? message, [FromForm] List<IFormFile> images)
    {
        var ticket = await AuthorizedTicket(ticketId);
        if (ticket is null) return NotFound();
        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && ticket.Status == SupportTicketStatuses.Resolved)
            return Conflict(new { error="This conversation is resolved. Create a new ticket to get more help." });
        message = message?.Trim();
        if ((message?.Length ?? 0) > 5000 || (message?.Length ?? 0) == 0 && (images?.Count ?? 0) == 0 || (images?.Count ?? 0) > MaxFiles)
            return BadRequest(new { error="Add a message of up to 5,000 characters or attach up to four images." });

        var prepared = new List<(string name, string type, string display, long length)>();
        Directory.CreateDirectory(StorageRoot(env));
        try
        {
            foreach (var image in images ?? [])
            {
                if (image.Length is <= 0 or > MaxBytes) throw new InvalidDataException("Each image must be smaller than 5 MB.");
                await using var stream = new MemoryStream();
                await image.CopyToAsync(stream);
                var bytes = stream.ToArray();
                var type = DetectType(bytes);
                var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
                var validExtension = type switch
                {
                    "image/jpeg" => extension is ".jpg" or ".jpeg",
                    "image/png" => extension == ".png",
                    "image/webp" => extension == ".webp",
                    _ => false
                };
                if (type is null || !validExtension || !string.Equals(image.ContentType, type, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Use a JPEG, PNG, or WebP image with a matching file type.");
                var storageName = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)) + "." + (type == "image/jpeg" ? "jpg" : type[6..]);
                await System.IO.File.WriteAllBytesAsync(Path.Combine(StorageRoot(env), storageName), bytes);
                var safeName = Path.GetFileName(image.FileName);
                prepared.Add((storageName, type, string.IsNullOrWhiteSpace(safeName) ? "Image" : safeName[..Math.Min(100, safeName.Length)], bytes.Length));
            }
            var userId = users.GetUserId(User)!;
            var staff = isAdmin;
            var now = DateTime.UtcNow;
            var item = new SupportTicketMessage { SupportTicketId=ticketId, SenderUserId=userId, Body=message ?? "", IsStaff=staff, CreatedAt=now };
            foreach (var file in prepared) item.Attachments.Add(new SupportTicketAttachment { StorageName=file.name, ContentType=file.type, DisplayName=file.display, Length=file.length });
            db.SupportTicketMessages.Add(item);
            ticket.UpdatedAt = now;
            ticket.Status = staff ? SupportTicketStatuses.WaitingForCustomer : SupportTicketStatuses.Open;
            await db.SaveChangesAsync();
            var payload = new { id=item.Id, sender=staff ? "ShopProject Support" : "Customer", isStaff=staff, body=item.Body, createdAt=now,
                attachments=item.Attachments.Select(a => new { id=a.Id, name=a.DisplayName, type=a.ContentType, url=Url.Action("Attachment", new { attachmentId=a.Id }) }) };
            try { await hub.Clients.Group(SupportTicketHub.Group(ticketId)).SendAsync("MessageReceived", payload); } catch { /* clients recover from the persisted message through polling */ }
            try { await hub.Clients.Group(SupportTicketHub.Group(ticketId)).SendAsync("TicketUpdated", new { status=ticket.Status, priority=ticket.Priority, updatedAt=now }); } catch { }
            await PublishInboxChanged(ticketId, ticket.CustomerUserId);
            return Json(new { message=payload, status=ticket.Status, updatedAt=now });
        }
        catch (InvalidDataException ex)
        {
            foreach (var file in prepared) TryDelete(file.name);
            return BadRequest(new { error=ex.Message });
        }
        catch
        {
            foreach (var file in prepared) TryDelete(file.name);
            throw;
        }
    }

    [HttpGet("attachment/{attachmentId:int}")]
    public async Task<IActionResult> Attachment(int attachmentId)
    {
        var attachment = await db.SupportTicketAttachments.AsNoTracking().Where(a => a.Id == attachmentId)
            .Select(a => new { a.StorageName, a.ContentType, a.DisplayName, ticketId=a.Message!.SupportTicketId }).FirstOrDefaultAsync();
        if (attachment is null || await AuthorizedTicket(attachment.ticketId) is null) return NotFound();
        var path = Path.Combine(StorageRoot(env), Path.GetFileName(attachment.StorageName));
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, attachment.ContentType, enableRangeProcessing: true);
    }

    private Task<SupportTicket?> AuthorizedTicket(int id)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Task.FromResult<SupportTicket?>(null);
        return db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id && (t.CustomerUserId == userId || User.IsInRole("Admin")));
    }
    private async Task PublishInboxChanged(int ticketId, string customerUserId)
    {
        try
        {
            await hub.Clients.Group(SupportTicketHub.InboxGroup(null)).SendAsync("InboxChanged", new { ticketId });
            await hub.Clients.Group(SupportTicketHub.InboxGroup(customerUserId)).SendAsync("InboxChanged", new { ticketId });
        }
        catch { /* inbox snapshots recover through fallback polling */ }
    }
    private void TryDelete(string name) { try { System.IO.File.Delete(Path.Combine(StorageRoot(env), Path.GetFileName(name))); } catch { } }
    private static string? DetectType(byte[] b)
    {
        if (b.Length >= 3 && b[0] == 0xff && b[1] == 0xd8 && b[2] == 0xff) return "image/jpeg";
        if (b.Length >= 8 && b.AsSpan(0, 8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})) return "image/png";
        if (b.Length >= 12 && b.AsSpan(0,4).SequenceEqual("RIFF"u8) && b.AsSpan(8,4).SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
}
