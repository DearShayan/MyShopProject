using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace ShopProject.Web.Services.Recaptcha;

public class RecaptchaService : IRecaptchaService
{
    private readonly HttpClient _http;
    private readonly RecaptchaSettings _settings;

    private readonly ILogger<RecaptchaService> _logger;

    public RecaptchaService(HttpClient http, IOptions<RecaptchaSettings> options, ILogger<RecaptchaService> logger)
    {
        _http = http;
        _settings = options.Value;
        _logger = logger;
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

        try
        {
            using var resp = await _http.PostAsync("https://www.google.com/recaptcha/api/siteverify", new FormUrlEncodedContent(data));
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("reCAPTCHA siteverify returned non-success status code {StatusCode}", resp.StatusCode);
                return false;
            }

            var result = await resp.Content.ReadFromJsonAsync<RecaptchaResponse>();
            if (result is null)
            {
                _logger.LogWarning("reCAPTCHA siteverify returned empty body");
                return false;
            }

            if (!result.Success)
            {
                _logger.LogInformation("reCAPTCHA validation failed. Error codes: {Errors}", result.ErrorCodes == null ? "(none)" : string.Join(",", result.ErrorCodes));
            }

            return result.Success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception while verifying reCAPTCHA");
            return false;
        }
    }

    private class RecaptchaResponse
    {
        public bool Success { get; set; }
        public string[]? ErrorCodes { get; set; }
    }
}
