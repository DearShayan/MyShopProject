using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Services;

public sealed class ShopBotSettingsStore(ApplicationDbContext db, IOptionsMonitor<ShopBotSettings> defaults)
{
    public async Task<ShopBotSettings> GetAsync(CancellationToken ct = default)
    {
        var configured = JsonSerializer.Deserialize<ShopBotSettings>(JsonSerializer.Serialize(defaults.CurrentValue))!;
        var saved = await db.ShopBotAdminSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == 1, ct);
        if (saved is null) return configured;
        configured.Enabled = saved.Enabled;
        configured.Model = saved.Model;
        configured.SuggestedQuestions = JsonSerializer.Deserialize<string[]>(saved.SuggestedQuestionsJson) ?? [];
        configured.MaxMessageLength = saved.MaxMessageLength;
        configured.RateLimitPerMinute = saved.RateLimitPerMinute;
        configured.AnonymousRetentionDays = saved.AnonymousRetentionDays;
        configured.AuthenticatedRetentionDays = saved.AuthenticatedRetentionDays;
        return configured;
    }

    public async Task SaveAsync(ShopBotSettings value, CancellationToken ct = default)
    {
        var saved = await db.ShopBotAdminSettings.FirstOrDefaultAsync(s => s.Id == 1, ct);
        if (saved is null) db.ShopBotAdminSettings.Add(saved = new ShopBotAdminSettings { Id = 1 });
        saved.Enabled = value.Enabled;
        saved.Model = value.Model;
        saved.SuggestedQuestionsJson = JsonSerializer.Serialize(value.SuggestedQuestions);
        saved.MaxMessageLength = value.MaxMessageLength;
        saved.RateLimitPerMinute = value.RateLimitPerMinute;
        saved.AnonymousRetentionDays = value.AnonymousRetentionDays;
        saved.AuthenticatedRetentionDays = value.AuthenticatedRetentionDays;
        await db.SaveChangesAsync(ct);
    }
}
