namespace ShopProject.Web.Services;

public interface IShopBotService
{
    Task<string> ReplyAsync(string message, IReadOnlyList<(string Role, string Content)> history, CancellationToken cancellationToken);
}
