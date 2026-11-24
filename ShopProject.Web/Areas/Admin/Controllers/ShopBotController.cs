using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;
using ShopProject.Web.Services;

namespace ShopProject.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class ShopBotController(ApplicationDbContext db, ShopBotSettingsStore settings, IConfiguration config) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var current = await settings.GetAsync(ct);
        ViewBag.TotalConversations = await db.ShopBotConversations.CountAsync(ct);
        ViewBag.TotalMessages = await db.ShopBotMessages.CountAsync(ct);
        ViewBag.MessagesToday = await db.ShopBotMessages.CountAsync(m => m.CreatedAt >= DateTime.UtcNow.Date, ct);
        ViewBag.Recent = await GetRecentConversationsAsync(ct);
        return View(new ShopBotAdminSettingsViewModel { Enabled = current.Enabled, Model = current.Model, SuggestedQuestions = string.Join(Environment.NewLine, current.SuggestedQuestions), MaxMessageLength = current.MaxMessageLength, RateLimitPerMinute = current.RateLimitPerMinute, AnonymousRetentionDays = current.AnonymousRetentionDays, AuthenticatedRetentionDays = current.AuthenticatedRetentionDays, ProviderConfigured = !string.IsNullOrWhiteSpace(config["OpenAI:ApiKey"]) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ShopBotAdminSettingsViewModel input, CancellationToken ct)
    {
        input.Model = input.Model?.Trim() ?? "";
        var questions = (input.SuggestedQuestions ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(10).ToArray();
        if (questions.Any(q => q.Length > 200)) ModelState.AddModelError(nameof(input.SuggestedQuestions), "Each suggested question must be 200 characters or fewer.");
        if (!ModelState.IsValid) return View("Index", await RebuildAsync(input, ct));
        var current = await settings.GetAsync(ct);
        current.Enabled = input.Enabled; current.Model = input.Model; current.SuggestedQuestions = questions;
        current.MaxMessageLength = input.MaxMessageLength; current.RateLimitPerMinute = input.RateLimitPerMinute;
        current.AnonymousRetentionDays = input.AnonymousRetentionDays; current.AuthenticatedRetentionDays = input.AuthenticatedRetentionDays;
        await settings.SaveAsync(current, ct);
        TempData["AdminSuccess"] = "ShopBot settings saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Conversation(int id, CancellationToken ct)
    {
        var conversation = await db.ShopBotConversations.AsNoTracking().Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.UserId,
                c.AnonymousKey,
                c.CreatedAt,
                c.UpdatedAt,
                Messages = c.Messages.OrderBy(m => m.Id).Select(m => new ShopBotMessageItemViewModel
                {
                    Id = m.Id,
                    Role = m.Role,
                    Content = m.Content,
                    CreatedAt = m.CreatedAt
                }).ToList()
            }).FirstOrDefaultAsync(ct);

        if (conversation is null) return NotFound();

        string? userEmail = null;
        string? userName = null;
        string? userRole = null;
        if (!string.IsNullOrWhiteSpace(conversation.UserId))
        {
            var user = await db.Users.AsNoTracking()
                .Where(u => u.Id == conversation.UserId)
                .Select(u => new { u.Email, u.UserName })
                .FirstOrDefaultAsync(ct);
            if (user != null)
            {
                userEmail = user.Email;
                userName = user.UserName;
            }

            var roles = await (from ur in db.UserRoles.AsNoTracking()
                               join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                               where ur.UserId == conversation.UserId
                               select r.Name).ToListAsync(ct);
            if (roles.Any(r => string.Equals(r, "Admin", StringComparison.OrdinalIgnoreCase)))
            {
                userRole = "Admin";
            }
            else if (roles.Count > 0)
            {
                userRole = roles[0];
            }
            else
            {
                userRole = "Customer";
            }
        }

        var currentSettings = await settings.GetAsync(ct);

        var model = new ShopBotConversationDetailsViewModel
        {
            Id = conversation.Id,
            UserId = conversation.UserId,
            UserEmail = userEmail,
            UserName = userName,
            UserRole = userRole,
            AnonymousKey = conversation.AnonymousKey,
            CreatedAt = conversation.CreatedAt,
            UpdatedAt = conversation.UpdatedAt,
            ActiveModel = currentSettings.Model,
            Messages = conversation.Messages
        };

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConversation(int id, CancellationToken ct)
    {
        var conversation = await db.ShopBotConversations.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (conversation is not null)
        {
            db.ShopBotConversations.Remove(conversation);
            await db.SaveChangesAsync(ct);
            TempData["AdminSuccess"] = $"Conversation #{id} and its message logs were successfully deleted.";
        }
        else
        {
            TempData["AdminError"] = $"Conversation #{id} could not be found.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<ShopBotConversationListItemViewModel>> GetRecentConversationsAsync(CancellationToken ct)
    {
        var conversations = await (from c in db.ShopBotConversations.AsNoTracking()
                                   join u in db.Users.AsNoTracking() on c.UserId equals u.Id into userGroup
                                   from u in userGroup.DefaultIfEmpty()
                                   orderby c.UpdatedAt descending
                                   select new
                                   {
                                       c.Id,
                                       c.UserId,
                                       UserEmail = u != null ? u.Email : null,
                                       UserName = u != null ? u.UserName : null,
                                       c.CreatedAt,
                                       c.UpdatedAt,
                                       MessageCount = c.Messages.Count
                                   }).Take(100).ToListAsync(ct);

        var userIds = conversations.Where(c => c.UserId != null).Select(c => c.UserId!).Distinct().ToList();
        var rolesByUser = await (from ur in db.UserRoles.AsNoTracking()
                                 join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                                 where userIds.Contains(ur.UserId)
                                 select new { ur.UserId, r.Name }).ToListAsync(ct);

        var rolesMap = rolesByUser
            .GroupBy(x => x.UserId)
            .ToDictionary(
                g => g.Key,
                g => g.Any(x => string.Equals(x.Name, "Admin", StringComparison.OrdinalIgnoreCase))
                    ? "Admin"
                    : (g.FirstOrDefault()?.Name ?? "Customer")
            );

        return conversations.Select(c => new ShopBotConversationListItemViewModel
        {
            Id = c.Id,
            UserId = c.UserId,
            UserEmail = c.UserEmail,
            UserName = c.UserName,
            UserRole = c.UserId != null ? rolesMap.GetValueOrDefault(c.UserId, "Customer") : null,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt,
            MessageCount = c.MessageCount
        }).ToList();
    }

    private async Task<ShopBotAdminSettingsViewModel> RebuildAsync(ShopBotAdminSettingsViewModel input, CancellationToken ct)
    {
        ViewBag.TotalConversations = await db.ShopBotConversations.CountAsync(ct);
        ViewBag.TotalMessages = await db.ShopBotMessages.CountAsync(ct);
        ViewBag.MessagesToday = await db.ShopBotMessages.CountAsync(m => m.CreatedAt >= DateTime.UtcNow.Date, ct);
        ViewBag.Recent = await GetRecentConversationsAsync(ct);
        input.ProviderConfigured = !string.IsNullOrWhiteSpace(config["OpenAI:ApiKey"]);
        return input;
    }
}
