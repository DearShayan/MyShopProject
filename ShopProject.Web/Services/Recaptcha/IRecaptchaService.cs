using System.Threading.Tasks;

namespace ShopProject.Web.Services.Recaptcha;

public interface IRecaptchaService
{
    Task<bool> VerifyAsync(string token, string? remoteIp = null);
}
