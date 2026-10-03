using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Identity;

namespace ShopProject.Web.Data;

public static class AdminSeeder
{
    public static async Task SeedAdminAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        var adminEmail = configuration["AdminEmail"]?.Trim();

        if (string.IsNullOrWhiteSpace(adminEmail))
            return;

        var user = await userManager.FindByEmailAsync(adminEmail);

        if (user is null)
            return;

        if (!await userManager.IsInRoleAsync(user, "Admin"))
            await userManager.AddToRoleAsync(user, "Admin");

        if (await userManager.IsInRoleAsync(user, "Customer"))
            await userManager.RemoveFromRoleAsync(user, "Customer");
    }
}
