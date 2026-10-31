using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopProject.Web.Data;

namespace ShopProject.Web.Services;

public sealed class ShopBotRetentionService(IServiceScopeFactory scopeFactory, ILogger<ShopBotRetentionService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(12));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var settings = await scope.ServiceProvider.GetRequiredService<ShopBotSettingsStore>().GetAsync(stoppingToken);
                var anonCutoff = DateTime.UtcNow.AddDays(-Math.Clamp(settings.AnonymousRetentionDays, 1, 3650));
                var userCutoff = DateTime.UtcNow.AddDays(-Math.Clamp(settings.AuthenticatedRetentionDays, 1, 3650));
                var expired = db.ShopBotConversations.Where(c => c.UserId == null ? c.UpdatedAt < anonCutoff : c.UpdatedAt < userCutoff);
                await expired.ExecuteDeleteAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "ShopBot conversation retention cleanup failed."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
