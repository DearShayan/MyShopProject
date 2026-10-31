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
        ViewBag.Recent = await db.ShopBotConversations.AsNoTracking().OrderByDescending(c => c.UpdatedAt).Take(100)
            .Select(c => new { c.Id, c.UserId, c.CreatedAt, c.UpdatedAt, MessageCount = c.Messages.Count }).ToListAsync(ct);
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
            .Select(c => new { c.Id, c.UserId, c.CreatedAt, c.UpdatedAt, Messages = c.Messages.OrderBy(m => m.Id).Select(m => new { m.Role, m.Content, m.CreatedAt }).ToList() }).FirstOrDefaultAsync(ct);
        return conversation is null ? NotFound() : View(conversation);
    }

    private async Task<ShopBotAdminSettingsViewModel> RebuildAsync(ShopBotAdminSettingsViewModel input, CancellationToken ct)
    {
        ViewBag.TotalConversations = await db.ShopBotConversations.CountAsync(ct); ViewBag.TotalMessages = await db.ShopBotMessages.CountAsync(ct); ViewBag.MessagesToday = await db.ShopBotMessages.CountAsync(m => m.CreatedAt >= DateTime.UtcNow.Date, ct);
        ViewBag.Recent = await db.ShopBotConversations.AsNoTracking().OrderByDescending(c => c.UpdatedAt).Take(100).Select(c => new { c.Id, c.UserId, c.CreatedAt, c.UpdatedAt, MessageCount = c.Messages.Count }).ToListAsync(ct);
        input.ProviderConfigured = !string.IsNullOrWhiteSpace(config["OpenAI:ApiKey"]); return input;
    }
}
