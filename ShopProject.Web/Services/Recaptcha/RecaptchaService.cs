using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;

namespace ShopProject.Web.Services.Recaptcha;

public class RecaptchaService : IRecaptchaService
{
    private readonly HttpClient _http;
    private readonly RecaptchaSettings _settings;

    public RecaptchaService(HttpClient http, IOptions<RecaptchaSettings> options)
    {
        _http = http;
        _settings = options.Value;
    }

    public async Task<bool> VerifyAsync(string token, string? remoteIp = null)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;

        var data = new Dictionary<string, string>
        {
            ["secret"] = _settings.SecretKey,
            ["response"] = token
        };
        if (!string.IsNullOrEmpty(remoteIp)) data["remoteip"] = remoteIp;

        using var resp = await _http.PostAsync("https://www.google.com/recaptcha/api/siteverify", new FormUrlEncodedContent(data));
        if (!resp.IsSuccessStatusCode) return false;

        var result = await resp.Content.ReadFromJsonAsync<RecaptchaResponse>();
        return result?.Success == true;
    }

    private class RecaptchaResponse
    {
        public bool Success { get; set; }
        public string[]? ErrorCodes { get; set; }
    }
}
