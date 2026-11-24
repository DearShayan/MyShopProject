using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Moq;
using ShopProject.Web.Areas.Admin.Controllers;
using ShopProject.Web.Data;
using ShopProject.Web.Models;
using ShopProject.Web.Services;
using Xunit;

namespace ShopProject.Web.Tests;

public class ShopBotAdminControllerTests
{
    private static ApplicationDbContext CreateDb(string name)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static (ShopBotController controller, ApplicationDbContext db) CreateController(string dbName)
    {
        var db = CreateDb(dbName);
        var monitor = new Mock<IOptionsMonitor<ShopBotSettings>>();
        monitor.SetupGet(o => o.CurrentValue).Returns(new ShopBotSettings { Model = "test-model" });
        var settingsStore = new ShopBotSettingsStore(db, monitor.Object);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["OpenAI:ApiKey"] = "test-key"
        }).Build();

        var controller = new ShopBotController(db, settingsStore, config);
        var httpContext = new DefaultHttpContext();
        var tempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        controller.TempData = tempData;
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        return (controller, db);
    }

    [Fact]
    public async Task Conversation_ReturnsNotFound_WhenDoesNotExist()
    {
        var (controller, _) = CreateController(nameof(Conversation_ReturnsNotFound_WhenDoesNotExist));
        var result = await controller.Conversation(999, CancellationToken.None);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Conversation_ReturnsViewModel_WithMessagesAndCustomerInfo()
    {
        var (controller, db) = CreateController(nameof(Conversation_ReturnsViewModel_WithMessagesAndCustomerInfo));

        var user = new ApplicationUser
        {
            Id = "cust-1",
            UserName = "Alice",
            Email = "alice@example.com"
        };
        db.Users.Add(user);

        var convo = new ShopBotConversation
        {
            UserId = "cust-1",
            AnonymousKey = "key-123",
            CreatedAt = DateTime.UtcNow.AddMinutes(-10),
            UpdatedAt = DateTime.UtcNow
        };
        convo.Messages.Add(new ShopBotMessage { Role = "user", Content = "Hello bot", CreatedAt = DateTime.UtcNow.AddMinutes(-9) });
        convo.Messages.Add(new ShopBotMessage { Role = "assistant", Content = "Hello customer!", CreatedAt = DateTime.UtcNow.AddMinutes(-8) });

        db.ShopBotConversations.Add(convo);
        await db.SaveChangesAsync();

        var result = await controller.Conversation(convo.Id, CancellationToken.None);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ShopBotConversationDetailsViewModel>(viewResult.Model);

        Assert.Equal(convo.Id, model.Id);
        Assert.Equal("cust-1", model.UserId);
        Assert.Equal("alice@example.com", model.UserEmail);
        Assert.Equal("Alice", model.UserName);
        Assert.Equal("alice@example.com", model.DisplayUser);
        Assert.True(model.IsCustomer);
        Assert.Equal(2, model.TotalMessages);
        Assert.Equal(1, model.UserMessagesCount);
        Assert.Equal(1, model.BotMessagesCount);
        Assert.Equal(0, model.OtherMessagesCount);
        Assert.Equal("test-model", model.ActiveModel);
        Assert.Equal("key-123", model.AnonymousKey);
    }

    [Fact]
    public async Task Conversation_HandlesAnonymousVisitorProperly()
    {
        var (controller, db) = CreateController(nameof(Conversation_HandlesAnonymousVisitorProperly));

        var convo = new ShopBotConversation
        {
            UserId = null,
            AnonymousKey = "anon-key-xyz",
            CreatedAt = DateTime.UtcNow.AddMinutes(-5),
            UpdatedAt = DateTime.UtcNow
        };
        convo.Messages.Add(new ShopBotMessage { Role = "user", Content = "Anonymous query", CreatedAt = DateTime.UtcNow.AddMinutes(-4) });

        db.ShopBotConversations.Add(convo);
        await db.SaveChangesAsync();

        var result = await controller.Conversation(convo.Id, CancellationToken.None);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ShopBotConversationDetailsViewModel>(viewResult.Model);

        Assert.Equal(convo.Id, model.Id);
        Assert.Null(model.UserId);
        Assert.False(model.IsCustomer);
        Assert.Equal("Anonymous Visitor", model.DisplayUser);
        Assert.Single(model.Messages);
    }

    [Fact]
    public async Task DeleteConversation_RemovesConversation_AndSetsSuccessFlash()
    {
        var (controller, db) = CreateController(nameof(DeleteConversation_RemovesConversation_AndSetsSuccessFlash));

        var convo = new ShopBotConversation
        {
            UserId = null,
            AnonymousKey = "del-key",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        convo.Messages.Add(new ShopBotMessage { Role = "user", Content = "Message to delete" });
        db.ShopBotConversations.Add(convo);
        await db.SaveChangesAsync();

        var result = await controller.DeleteConversation(convo.Id, CancellationToken.None);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ShopBotController.Index), redirect.ActionName);

        Assert.Null(await db.ShopBotConversations.FindAsync(convo.Id));
        Assert.Empty(await db.ShopBotMessages.Where(m => m.ConversationId == convo.Id).ToListAsync());
        Assert.Contains("deleted", controller.TempData["AdminSuccess"]?.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Index_ReturnsViewModel_AndPopulatesRecentConversations()
    {
        var (controller, db) = CreateController(nameof(Index_ReturnsViewModel_AndPopulatesRecentConversations));

        var convo = new ShopBotConversation
        {
            UserId = null,
            AnonymousKey = "index-key",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        convo.Messages.Add(new ShopBotMessage { Role = "user", Content = "Hi" });
        db.ShopBotConversations.Add(convo);
        await db.SaveChangesAsync();

        var result = await controller.Index(CancellationToken.None);
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.IsType<ShopBotAdminSettingsViewModel>(viewResult.Model);

        var recent = Assert.IsAssignableFrom<List<ShopBotConversationListItemViewModel>>(controller.ViewData["Recent"]);
        Assert.Single(recent);
        Assert.Equal(convo.Id, recent[0].Id);
        Assert.Equal(1, recent[0].MessageCount);
    }

    [Fact]
    public async Task Conversation_DetectsAdminRole_Properly()
    {
        var (controller, db) = CreateController(nameof(Conversation_DetectsAdminRole_Properly));

        var adminUser = new ApplicationUser
        {
            Id = "admin-1",
            UserName = "shayan",
            Email = "shayan1391rz@gmail.com"
        };
        db.Users.Add(adminUser);

        var adminRole = new Microsoft.AspNetCore.Identity.IdentityRole
        {
            Id = "role-admin",
            Name = "Admin",
            NormalizedName = "ADMIN"
        };
        db.Roles.Add(adminRole);

        db.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string>
        {
            UserId = "admin-1",
            RoleId = "role-admin"
        });

        var convo = new ShopBotConversation
        {
            UserId = "admin-1",
            AnonymousKey = "admin-session-key",
            CreatedAt = DateTime.UtcNow.AddMinutes(-20),
            UpdatedAt = DateTime.UtcNow
        };
        convo.Messages.Add(new ShopBotMessage { Role = "user", Content = "سلام", CreatedAt = DateTime.UtcNow.AddMinutes(-19) });
        convo.Messages.Add(new ShopBotMessage { Role = "assistant", Content = "<think>greeting</think>\nسلام! چطور می‌توانم کمک کنم؟", CreatedAt = DateTime.UtcNow.AddMinutes(-18) });

        db.ShopBotConversations.Add(convo);
        await db.SaveChangesAsync();

        var result = await controller.Conversation(convo.Id, CancellationToken.None);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ShopBotConversationDetailsViewModel>(viewResult.Model);

        Assert.Equal(convo.Id, model.Id);
        Assert.Equal("admin-1", model.UserId);
        Assert.Equal("shayan1391rz@gmail.com", model.UserEmail);
        Assert.Equal("Admin", model.UserRole);
        Assert.True(model.IsAdmin);
        Assert.True(model.IsRegisteredUser);
        Assert.False(model.IsCustomer);
        Assert.Equal("Administrator", model.RoleDisplay);
        Assert.Equal("Admin", model.RoleBadgeText);
        Assert.Equal("shayan1391rz@gmail.com", model.DisplayUser);
    }
}