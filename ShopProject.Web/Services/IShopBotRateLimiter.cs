namespace ShopProject.Web.Services;

public interface IShopBotRateLimiter
{
    bool TryAcquire(string identity, int limit, DateTime utcNow);
}
