using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;
using ShopProject.Web.Services;

namespace ShopProject.Web.Controllers;

[Route("shopbot")]
public class ShopBotController(ApplicationDbContext db, IShopBotService bot, UserManager<ApplicationUser> users, ShopBotSettingsStore settings, IConfiguration configuration, IShopBotRateLimiter rateLimiter) : Controller
{
    private const string CookieName = "ShopBot.Session";

    [HttpGet("config")]
    public async Task<IActionResult> Config(CancellationToken ct) { var config = await settings.GetAsync(ct); return Json(new { enabled = config.Enabled, configured = !string.IsNullOrWhiteSpace(configuration["OpenAI:ApiKey"]), questions = config.SuggestedQuestions, maxMessageLength = config.MaxMessageLength }); }

    [HttpGet("history")]
    public async Task<IActionResult> History(CancellationToken ct)
    {
        if (!(await settings.GetAsync(ct)).Enabled) return StatusCode(503);
        var conversation = await GetOrCreateAsync(ct);
        var messages = await db.ShopBotMessages.AsNoTracking().Where(m => m.ConversationId == conversation.Id).OrderByDescending(m => m.Id).Take(40).OrderBy(m => m.Id).Select(m => new { role = m.Role, content = m.Content, at = m.CreatedAt }).ToListAsync(ct);
        return Json(new { id = conversation.Id, messages });
    }

    [HttpPost("message"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Message([FromForm] int conversationId, [FromForm] string message, CancellationToken ct)
    {
        var options = await settings.GetAsync(ct);
        if (!options.Enabled) return StatusCode(503, new { error = "ShopBot is currently disabled." });
        message = message?.Trim() ?? "";
        if (message.Length is 0 || message.Length > Math.Clamp(options.MaxMessageLength, 50, 4000)) return BadRequest(new { error = "Message is empty or too long." });
        var isAuthenticated = User.Identity?.IsAuthenticated == true;
        var rawCookie = Request.Cookies[CookieName];
        var identity = isAuthenticated
            ? "u:" + users.GetUserId(User)
            : "a:" + (IsValidAnonymousKey(rawCookie) ? rawCookie! : "none");
        if (!rateLimiter.TryAcquire(identity, options.RateLimitPerMinute, DateTime.UtcNow)) return StatusCode(429, new { error = "Please wait a moment before sending another message." });
        if (!isAuthenticated)
        {
            var remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (!string.IsNullOrWhiteSpace(remoteIp) && !rateLimiter.TryAcquire("ip:" + remoteIp, options.RateLimitPerMinute, DateTime.UtcNow))
                return StatusCode(429, new { error = "Please wait a moment before sending another message." });
        }
        var conversation = await GetOrCreateAsync(ct);
        if (conversationId != 0 && conversationId != conversation.Id) return NotFound();
        var prior = await db.ShopBotMessages.AsNoTracking().Where(m => m.ConversationId == conversation.Id).OrderByDescending(m => m.Id).Take(8).OrderBy(m => m.Id).Select(m => new { m.Role, m.Content }).ToListAsync(ct);
        var now = DateTime.UtcNow;
        db.ShopBotMessages.Add(new ShopBotMessage { ConversationId = conversation.Id, Role = "user", Content = message, CreatedAt = now });
        try
        {
            var answer = await bot.ReplyAsync(message, prior.Select(x => (x.Role, x.Content)).ToArray(), ct);
            if (answer.Length > 4000) answer = answer[..4000];
            db.ShopBotMessages.Add(new ShopBotMessage { ConversationId = conversation.Id, Role = "assistant", Content = answer, CreatedAt = DateTime.UtcNow });
            conversation.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return Json(new { reply = answer, at = DateTime.UtcNow });
        }
        catch (InvalidOperationException ex)
        {
            db.ShopBotMessages.RemoveRange(db.ShopBotMessages.Local.Where(m => m.ConversationId == conversation.Id && m.Role == "user" && m.CreatedAt == now));
            var safeMessage = ex.Message.StartsWith("ShopBot is unavailable", StringComparison.Ordinal)
                ? ex.Message
                : "ShopBot is temporarily unavailable.";
            return StatusCode(503, new { error = safeMessage });
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { return StatusCode(499); }
        catch { return StatusCode(502, new { error = "ShopBot could not reach the AI service. Please try again or contact support." }); }
    }

    [HttpPost("handoff"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Handoff([FromForm] int conversationId, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated != true) return Unauthorized(new { error = "Sign in to create a support ticket." });
        var userId = users.GetUserId(User)!;
        if (!rateLimiter.TryAcquire("handoff:" + userId, 5, DateTime.UtcNow))
            return StatusCode(429, new { error = "Please wait a moment before creating another support ticket." });
        var owner = await db.ShopBotConversations.AnyAsync(c => c.Id == conversationId && c.UserId == userId, ct);
        if (!owner) return NotFound();
        var transcript = await db.ShopBotMessages.AsNoTracking().Where(m => m.ConversationId == conversationId).OrderBy(m => m.Id).Take(20).Select(m => m.Role + ": " + m.Content).ToListAsync(ct);
        if (transcript.Count == 0) return BadRequest();
        var now = DateTime.UtcNow;
        var ticket = new SupportTicket { TicketNumber = "SP-" + now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16)), CustomerUserId = userId, Subject = "ShopBot AI support request", Category = "Other", Priority = SupportTicketPriorities.Normal, Status = SupportTicketStatuses.Open, CreatedAt = now, UpdatedAt = now };
        ticket.Messages.Add(new SupportTicketMessage { SenderUserId = userId, IsStaff = false, CreatedAt = now, Body = "Customer requested a human handoff. Conversation excerpt:\n\n" + string.Join("\n", transcript).Substring(0, Math.Min(4500, string.Join("\n", transcript).Length)) });
        db.SupportTickets.Add(ticket);
        await db.SaveChangesAsync(ct);
        return Json(new { url = Url.Action("Details", "Support", new { id = ticket.Id }) });
    }

    private async Task<ShopBotConversation> GetOrCreateAsync(CancellationToken ct)
    {
        string? userId = User.Identity?.IsAuthenticated == true ? users.GetUserId(User) : null;
        var anon = string.Empty;
        if (userId is null)
        {
            var candidate = Request.Cookies[CookieName];
            if (IsValidAnonymousKey(candidate))
            {
                anon = candidate!;
            }
            else
            {
                anon = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                Response.Cookies.Append(CookieName, anon, new CookieOptions { HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Strict, MaxAge = TimeSpan.FromDays(30), IsEssential = true });
            }
        }
        var existing = await db.ShopBotConversations.OrderByDescending(c => c.UpdatedAt).FirstOrDefaultAsync(c => userId != null ? c.UserId == userId : c.UserId == null && c.AnonymousKey == anon, ct);
        if (existing != null) return existing;
        var created = new ShopBotConversation { UserId = userId, AnonymousKey = anon };
        db.ShopBotConversations.Add(created);
        await db.SaveChangesAsync(ct);
        return created;
    }

    private static bool IsValidAnonymousKey(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length != 64) return false;
        foreach (var ch in value)
        {
            if (!Uri.IsHexDigit(ch)) return false;
        }
        return true;
    }
}
