using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using ShopProject.Web.Data;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

if (builder.Environment.IsDevelopment())
{
    var envFile = Path.Combine(builder.Environment.ContentRootPath, ".env");
    if (File.Exists(envFile))
    {
        DotNetEnv.Env.NoClobber().Load(envFile);
        // Re-add after loading so ASP.NET Core reads the dotenv values, while
        // pre-existing process environment variables retain precedence.
        builder.Configuration.AddEnvironmentVariables();
    }
}

var mvcBuilder = builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddSignalR();
builder.Services.AddScoped<ShopProject.Web.Services.SupportTicketReadService>();
builder.Services.AddScoped<ShopProject.Web.Services.ShopBotSettingsStore>();
builder.Services.AddSingleton<ShopProject.Web.Services.IShopBotRateLimiter, ShopProject.Web.Services.ShopBotRateLimiter>();
builder.Services.AddHostedService<ShopProject.Web.Services.ShopBotRetentionService>();
builder.Services.Configure<ShopProject.Web.Services.ShopBotSettings>(builder.Configuration.GetSection("ShopBot"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<ShopProject.Web.Services.IShopBotService, ShopProject.Web.Services.OpenAiShopBotService>(client => client.Timeout = TimeSpan.FromSeconds(35));
if (builder.Environment.IsDevelopment())
{
    mvcBuilder.AddRazorRuntimeCompilation();
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Recaptcha
var recaptchaSection = builder.Configuration.GetSection("Recaptcha");
builder.Services.Configure<ShopProject.Web.Services.Recaptcha.RecaptchaSettings>(recaptchaSection);
builder.Services.AddHttpClient<ShopProject.Web.Services.Recaptcha.IRecaptchaService, ShopProject.Web.Services.Recaptcha.RecaptchaService>();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.Name = "ShopProject.Auth";
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' https: data: blob:; style-src 'self'; script-src 'self' https://www.google.com https://www.gstatic.com https://cdnjs.cloudflare.com; connect-src 'self' https://www.google.com https://www.gstatic.com ws: wss:; frame-src https://www.google.com https://www.gstatic.com; font-src 'self' data:; object-src 'none'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
        return Task.CompletedTask;
    });
    await next();
});

if (!builder.Configuration.GetValue<bool>("DisableHttpsRedirection"))
    app.UseHttpsRedirection();
app.UseStatusCodePagesWithReExecute("/Home/NotFoundPage");
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (ApplicationDbContext db) =>
{
    try
    {
        var healthy = await db.Database.CanConnectAsync();
        return healthy
            ? Results.Json(new { status = "ok", database = true })
            : Results.Json(new { status = "degraded", database = false }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch
    {
        return Results.Json(new { status = "degraded", database = false }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapRazorPages();
app.MapHub<ShopProject.Web.Hubs.SupportTicketHub>("/hubs/support");
app.MapStaticAssets();
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<ApplicationDbContext>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    if (app.Environment.IsDevelopment())
        await db.Database.MigrateAsync();

    await DbInitializer.SeedRolesAsync(roleManager);
    await DbInitializer.SeedCatalogAsync(db);
    await AdminSeeder.SeedAdminAsync(userManager, builder.Configuration);
}

app.Run();
