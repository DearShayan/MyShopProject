using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Moq;
using ShopProject.Web.Data;
using ShopProject.Web.Models;
using ShopProject.Web.Services;
using ShopProject.Web.Controllers;
using Xunit;

namespace ShopProject.Web.Tests;

public class ShopBotServiceTests
{
    private static ApplicationDbContext CreateDb(string name)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(name).Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task SettingsStore_CreatesIdentityGeneratedRowAndUpdatesIt()
    {
        await using var db = CreateDb(nameof(SettingsStore_CreatesIdentityGeneratedRowAndUpdatesIt));
        var idProperty = db.Model.FindEntityType(typeof(ShopBotAdminSettings))!.FindProperty(nameof(ShopBotAdminSettings.Id))!;
        Assert.Equal(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAdd, idProperty.ValueGenerated);

        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>();
        monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        var store = new ShopBotSettingsStore(db, monitor.Object);

        await store.SaveAsync(new ShopBotSettings { Model = "first-model" });
        var created = await db.ShopBotAdminSettings.SingleAsync();
        Assert.True(created.Id > 0);
        Assert.Equal("first-model", created.Model);

        await store.SaveAsync(new ShopBotSettings { Model = "updated-model" });
        var updated = await db.ShopBotAdminSettings.SingleAsync();
        Assert.Equal(created.Id, updated.Id);
        Assert.Equal("updated-model", updated.Model);
    }

    [Fact]
    public async Task Reply_UsesOnlyActiveMatchingCatalogFacts()
    {
        await using var db = CreateDb(nameof(Reply_UsesOnlyActiveMatchingCatalogFacts));
        var category = new Category { Name = "Graphics" };
        db.Categories.Add(category);
        db.Products.AddRange(new Product { Name = "RTX Example", Description = "Gaming GPU", Price = 499.99m, Stock = 3, IsActive = true, Category = category }, new Product { Name = "RTX Hidden", Price = 1m, Stock = 0, IsActive = false, Category = category });
        await db.SaveChangesAsync();
        var handler = new CaptureHandler("{\"choices\":[{\"message\":{\"content\":\"RTX Example costs 499.99 and has 3 in stock.\"}}]}");
        var settings = new Mock<IOptionsMonitor<ShopBotSettings>>(); settings.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings { BaseUrl = "https://inference.dahl.global/v1/" });
        var store = new ShopBotSettingsStore(db, settings.Object);
        var service = new OpenAiShopBotService(new HttpClient(handler), db, new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["OpenAI:ApiKey"] = "test-only" }).Build(), store, NullLogger<OpenAiShopBotService>.Instance);
        var result = await service.ReplyAsync("RTX gaming GPU", [], CancellationToken.None);
        Assert.Equal("https://inference.dahl.global/v1/chat/completions", handler.RequestUri);
        Assert.Equal("Bearer test-only", handler.Authorization);
        Assert.Equal("application/json; charset=utf-8", handler.ContentType);
        Assert.Contains("\"model\":\"zai-org/GLM-5.3-Flash\"", handler.Body);
        Assert.Contains("499.99", handler.Body);
        Assert.Contains("RTX Example", handler.Body);
        Assert.Contains("\"CategoryType\":\"Graphics\"", GetSystemPrompt(handler));
        Assert.DoesNotContain("RTX Hidden", handler.Body);
        Assert.Contains("499.99", result);
    }

    [Theory]
    [InlineData("A normal reply.", "A normal reply.")]
    [InlineData("Before <think>private thought</think> after.", "Before  after.")]
    [InlineData("Start <think>first</think> middle <think>second</think> end.", "Start  middle  end.")]
    [InlineData("Before <ThInK>case-insensitive</tHiNk> after.", "Before  after.")]
    [InlineData("Visible\n<think>line one\nline two</think>\ntext", "Visible\n\ntext")]
    public async Task Reply_SanitizesReasoningBlocks(string content, string expected)
    {
        var result = await ReplyWithProviderContent(content);
        Assert.Equal(expected, result);
        Assert.DoesNotContain("think", result, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("<think>only reasoning</think>")]
    [InlineData("  <THINK>only reasoning</tHiNk>  ")]
    public async Task Reply_UsesFallbackWhenOnlyReasoningRemains(string content)
    {
        Assert.Equal("I couldn't prepare a response. Please try again.", await ReplyWithProviderContent(content));
    }

    [Fact]
    public async Task Reply_CatalogContextMarksStandaloneAndPrebuiltCategoriesAndRequiresEvidenceForStock()
    {
        await using var db = CreateDb(nameof(Reply_CatalogContextMarksStandaloneAndPrebuiltCategoriesAndRequiresEvidenceForStock));
        var gpuRoot = new Category { Name = "GPU" };
        var pcRoot = new Category { Name = "Gaming PCs" };
        db.Categories.AddRange(gpuRoot, pcRoot);
        db.Products.AddRange(
            new Product { Name = "Standalone GPU", Description = "Catalog description", Price = 200, Stock = 0, IsActive = true, Category = gpuRoot },
            new Product { Name = "Prebuilt with GPU", Description = "Catalog PC", Price = 1000, Stock = 0, IsActive = true, Category = pcRoot });
        await db.SaveChangesAsync();
        var handler = new CaptureHandler("{\"choices\":[{\"message\":{\"content\":\"Catalog checked.\"}}]}");
        var service = CreateService(db, handler);

        await service.ReplyAsync("GPU computer", [], CancellationToken.None);

        var prompt = GetSystemPrompt(handler);
        Assert.Contains("\"CategoryType\":\"GPU\"", prompt);
        Assert.Contains("\"CategoryType\":\"Gaming PCs\"", prompt);
        Assert.Contains("Report stock only from each matching product's Stock value", prompt);
        Assert.Contains("Do not present a prebuilt PC as a standalone component", prompt);
        Assert.DoesNotContain("\"Stock\":1", prompt);
    }

    private static async Task<string> ReplyWithProviderContent(string content)
    {
        await using var db = CreateDb(Guid.NewGuid().ToString());
        var service = CreateService(db, new CaptureHandler(System.Text.Json.JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } })));
        return await service.ReplyAsync("hello", [], CancellationToken.None);
    }

    private static OpenAiShopBotService CreateService(ApplicationDbContext db, CaptureHandler handler)
    {
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>();
        monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        return new OpenAiShopBotService(new HttpClient(handler), db,
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["OpenAI:ApiKey"] = "test-only" }).Build(),
            new ShopBotSettingsStore(db, monitor.Object), NullLogger<OpenAiShopBotService>.Instance);
    }

    private static string GetSystemPrompt(CaptureHandler handler)
    {
        using var request = System.Text.Json.JsonDocument.Parse(handler.Body);
        return request.RootElement.GetProperty("messages")[0].GetProperty("content").GetString()!;
    }

    [Fact]
    public async Task Reply_RejectsMissingApiKey()
    {
        await using var db = CreateDb(nameof(Reply_RejectsMissingApiKey));
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>(); monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        var service = new OpenAiShopBotService(new HttpClient(new CaptureHandler("{}")), db, new ConfigurationBuilder().Build(), new ShopBotSettingsStore(db, monitor.Object), NullLogger<OpenAiShopBotService>.Instance);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ReplyAsync("hello", [], CancellationToken.None));
    }

    [Fact]
    public async Task Reply_ParsesProviderErrorAsHttpException()
    {
        await using var db = CreateDb(nameof(Reply_ParsesProviderErrorAsHttpException));
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>(); monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        var service = new OpenAiShopBotService(new HttpClient(new CaptureHandler("{\"error\":{\"message\":\"rate limit reached\"}}", HttpStatusCode.TooManyRequests)), db, new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["OpenAI:ApiKey"] = "test-only" }).Build(), new ShopBotSettingsStore(db, monitor.Object), NullLogger<OpenAiShopBotService>.Instance);
        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => service.ReplyAsync("hello", [], CancellationToken.None));
        Assert.Equal(HttpStatusCode.TooManyRequests, exception.StatusCode);
    }

    [Fact]
    public void RateLimiter_EnforcesWindowAndSeparatesIdentities()
    {
        var limiter = new ShopBotRateLimiter(); var now = DateTime.UtcNow;
        Assert.True(limiter.TryAcquire("customer-a", 1, now));
        Assert.False(limiter.TryAcquire("customer-a", 1, now.AddSeconds(10)));
        Assert.True(limiter.TryAcquire("customer-b", 1, now.AddSeconds(10)));
        Assert.True(limiter.TryAcquire("customer-a", 1, now.AddMinutes(2)));
    }

    [Fact]
    public void AdminEndpoints_RequireAdminRole()
    {
        var authorization = typeof(ShopProject.Web.Areas.Admin.Controllers.ShopBotController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Equal("Admin", authorization.Roles);
    }

    [Fact]
    public async Task AnonymousHistory_IsolatedBySessionCookie()
    {
        await using var db = CreateDb(nameof(AnonymousHistory_IsolatedBySessionCookie));
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>(); monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        var settings = new ShopBotSettingsStore(db, monitor.Object);
        var manager = CreateUserManager();
        var first = MakeController(db, settings, manager, "session-one");
        var second = MakeController(db, settings, manager, "session-two");
        var one = Assert.IsType<JsonResult>(await first.History(CancellationToken.None));
        var two = Assert.IsType<JsonResult>(await second.History(CancellationToken.None));
        Assert.NotEqual(one.Value!.GetType().GetProperty("id")!.GetValue(one.Value), two.Value!.GetType().GetProperty("id")!.GetValue(two.Value));
    }

    [Fact]
    public async Task Handoff_RequiresAuthenticationAndConversationOwnership()
    {
        await using var db = CreateDb(nameof(Handoff_RequiresAuthenticationAndConversationOwnership));
        var conversation = new ShopBotConversation { UserId = "someone-else", AnonymousKey = string.Empty };
        conversation.Messages.Add(new ShopBotMessage { Role = "user", Content = "private" }); db.ShopBotConversations.Add(conversation); await db.SaveChangesAsync();
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>(); monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        var controller = MakeController(db, new ShopBotSettingsStore(db, monitor.Object), CreateUserManager(), null, "current-user");
        var result = await controller.Handoff(conversation.Id, CancellationToken.None);
        Assert.IsType<NotFoundResult>(result);
        Assert.Empty(db.SupportTickets);
    }

    [Fact]
    public async Task Handoff_CreatesTicketOnlyWhenAuthorizedEndpointIsCalled()
    {
        await using var db = CreateDb(nameof(Handoff_CreatesTicketOnlyWhenAuthorizedEndpointIsCalled));
        var conversation = new ShopBotConversation { UserId = "current-user", AnonymousKey = string.Empty };
        conversation.Messages.Add(new ShopBotMessage { Role = "user", Content = "Need assistance" }); db.ShopBotConversations.Add(conversation); await db.SaveChangesAsync();
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>(); monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        Assert.Empty(db.SupportTickets);
        var controller = MakeController(db, new ShopBotSettingsStore(db, monitor.Object), CreateUserManager(), userId: "current-user");
        Assert.IsType<JsonResult>(await controller.Handoff(conversation.Id, CancellationToken.None));
        Assert.Single(db.SupportTickets);
    }

    [Fact]
    public async Task Message_RejectsExcessiveLengthBeforeCallingProvider()
    {
        await using var db = CreateDb(nameof(Message_RejectsExcessiveLengthBeforeCallingProvider));
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>(); monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        var bot = new Mock<IShopBotService>();
        var controller = MakeController(db, new ShopBotSettingsStore(db, monitor.Object), CreateUserManager(), "length-session", bot: bot.Object);
        var result = await controller.Message(0, new string('x', 1201), CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(result);
        bot.Verify(b => b.ReplyAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<(string Role, string Content)>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Message_CannotAddressAnotherAnonymousSessionConversation()
    {
        await using var db = CreateDb(nameof(Message_CannotAddressAnotherAnonymousSessionConversation));
        var conversation = new ShopBotConversation { AnonymousKey = "first-session" }; db.ShopBotConversations.Add(conversation); await db.SaveChangesAsync();
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>(); monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        var controller = MakeController(db, new ShopBotSettingsStore(db, monitor.Object), CreateUserManager(), "second-session");
        Assert.IsType<NotFoundResult>(await controller.Message(conversation.Id, "hello", CancellationToken.None));
    }

    [Fact]
    public async Task Prompt_DoesNotIncludeCustomerOrderPrivateFields()
    {
        await using var db = CreateDb(nameof(Prompt_DoesNotIncludeCustomerOrderPrivateFields));
        db.Orders.Add(new Order { ApplicationUserId = "customer", CustomerName = "Private Person", Email = "private@example.invalid", Address = "Private street", City = "Secret City", PostalCode = "123", PaymentMethod = "Demo", Status = "Pending" }); await db.SaveChangesAsync();
        var handler = new CaptureHandler("{\"choices\":[{\"message\":{\"content\":\"I cannot access orders.\"}}]}");
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>(); monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings());
        var service = new OpenAiShopBotService(new HttpClient(handler), db, new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["OpenAI:ApiKey"] = "test-only" }).Build(), new ShopBotSettingsStore(db, monitor.Object), NullLogger<OpenAiShopBotService>.Instance);
        await service.ReplyAsync("where is my order", [], CancellationToken.None);
        Assert.DoesNotContain("Private Person", handler.Body); Assert.DoesNotContain("private@example.invalid", handler.Body); Assert.DoesNotContain("Private street", handler.Body);
    }

    private static UserManager<ApplicationUser> CreateUserManager() => new(Mock.Of<IUserStore<ApplicationUser>>(), Options.Create(new IdentityOptions()), new PasswordHasher<ApplicationUser>(), [], [], new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), Mock.Of<IServiceProvider>(), NullLogger<UserManager<ApplicationUser>>.Instance);

    private static ShopBotController MakeController(ApplicationDbContext db, ShopBotSettingsStore settings, UserManager<ApplicationUser> users, string? cookie = null, string? userId = null, IShopBotService? bot = null)
    {
        var context = new DefaultHttpContext();
        if (cookie is not null) context.Request.Headers.Cookie = "ShopBot.Session=" + cookie;
        if (userId is not null) context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "test"));
        var url = new Mock<IUrlHelper>(); url.Setup(x => x.Action(It.IsAny<UrlActionContext>())).Returns("/Support/Details/1");
        var controller = new ShopBotController(db, bot ?? Mock.Of<IShopBotService>(), users, settings, new ConfigurationBuilder().Build(), new ShopBotRateLimiter()) { ControllerContext = new ControllerContext { HttpContext = context }, Url = url.Object };
        return controller;
    }

    private sealed class CaptureHandler(string response, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public string Body { get; private set; } = "";
        public string? RequestUri { get; private set; }
        public string? Authorization { get; private set; }
        public string? ContentType { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri?.ToString();
            Authorization = request.Headers.Authorization?.ToString();
            ContentType = request.Content?.Headers.ContentType?.ToString();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(response, Encoding.UTF8, "application/json") };
        }
    }
}
