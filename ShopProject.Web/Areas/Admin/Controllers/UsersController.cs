using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private static readonly string[] ManagedRoles = ["Admin", "Customer"];

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;

    public UsersController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? role, string? status, int pageNumber = 1)
    {
        const int pageSize = 20;
        pageNumber = Math.Max(1, pageNumber);
        search = search?.Trim();
        role = ManagedRoles.Contains(role ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            ? ManagedRoles.First(r => r.Equals(role, StringComparison.OrdinalIgnoreCase))
            : null;
        status = status is "locked" or "active" ? status : null;

        var query = _userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(u =>
                (u.Email != null && u.Email.Contains(search)) ||
                (u.UserName != null && u.UserName.Contains(search)) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(search)));
        }

        if (role is not null)
        {
            var roleId = await _context.Roles.Where(r => r.Name == role).Select(r => r.Id).SingleOrDefaultAsync();
            query = query.Where(u => _context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }

        var now = DateTimeOffset.UtcNow;
        if (status == "locked") query = query.Where(u => u.LockoutEnabled && u.LockoutEnd != null && u.LockoutEnd > now);
        else if (status == "active") query = query.Where(u => !u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd <= now);

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        pageNumber = Math.Min(pageNumber, totalPages);
        var users = await query.OrderBy(u => u.Email).ThenBy(u => u.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        var userIds = users.Select(u => u.Id).ToArray();
        var rolesByUser = await (from userRole in _context.UserRoles
                                 join identityRole in _context.Roles on userRole.RoleId equals identityRole.Id
                                 where userIds.Contains(userRole.UserId)
                                 select new { userRole.UserId, identityRole.Name })
            .ToListAsync();
        var orderCounts = await _context.Orders.Where(o => userIds.Contains(o.ApplicationUserId))
            .GroupBy(o => o.ApplicationUserId).Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);
        var rolesByUserId = rolesByUser.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.Select(x => x.Name!).ToArray());
        var items = users.Select(user => new AdminUserViewModel
        {
            Id = user.Id,
            Email = user.Email,
            UserName = user.UserName,
            PhoneNumber = user.PhoneNumber,
            EmailConfirmed = user.EmailConfirmed,
            IsLockedOut = user.LockoutEnabled && user.LockoutEnd > now,
            LockoutEnd = user.LockoutEnd,
            Roles = rolesByUserId.GetValueOrDefault(user.Id) ?? Array.Empty<string>(),
            OrderCount = orderCounts.GetValueOrDefault(user.Id)
        }).ToList();

        var adminRoleId = await _context.Roles.Where(r => r.Name == "Admin").Select(r => r.Id).SingleOrDefaultAsync();
        var customerRoleId = await _context.Roles.Where(r => r.Name == "Customer").Select(r => r.Id).SingleOrDefaultAsync();

        return View(new AdminUsersViewModel
        {
            Users = items,
            Search = search,
            Role = role,
            Status = status,
            TotalUsers = await _userManager.Users.CountAsync(),
            AdminUsers = await _context.UserRoles.CountAsync(ur => ur.RoleId == adminRoleId),
            CustomerUsers = await _context.UserRoles.CountAsync(ur => ur.RoleId == customerRoleId),
            LockedUsers = await _userManager.Users.CountAsync(u => u.LockoutEnabled && u.LockoutEnd != null && u.LockoutEnd > now),
            Pagination = new PaginationInfo { PageNumber = pageNumber, PageSize = pageSize, TotalItems = totalItems }
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateUserViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel input)
    {
        input.Email = input.Email?.Trim() ?? string.Empty;
        input.Role = ManagedRoles.FirstOrDefault(r => r.Equals(input.Role, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(input.Role))
            ModelState.AddModelError(nameof(input.Role), "Choose a valid role.");

        if (!ModelState.IsValid) return View(input);

        var user = new ApplicationUser { UserName = input.Email, Email = input.Email, EmailConfirmed = true };
        var result = await _userManager.CreateAsync(user, input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(input);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, input.Role);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            foreach (var error in roleResult.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(input);
        }

        TempData["AdminSuccess"] = $"User {input.Email} created as {input.Role}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRole(string id, string role, string? search, string? status, int pageNumber = 1, string? returnRole = null)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();
        var returnValues = new { search, role = returnRole, status, pageNumber };
        var targetRole = ManagedRoles.FirstOrDefault(x => x.Equals(role, StringComparison.OrdinalIgnoreCase));
        if (targetRole is null)
        {
            TempData["AdminError"] = "Invalid role selected.";
            return RedirectToAction(nameof(Index), returnValues);
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        var currentUserId = _userManager.GetUserId(User);
        if (id == currentUserId && !targetRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            TempData["AdminError"] = "You cannot remove your own Admin access.";
            return RedirectToAction(nameof(Index), returnValues);
        }

        var roles = await _userManager.GetRolesAsync(user);
        var targetAlreadyAssigned = roles.Any(r => r.Equals(targetRole, StringComparison.OrdinalIgnoreCase));
        var removeRoles = roles.Where(r => !r.Equals(targetRole, StringComparison.OrdinalIgnoreCase)).ToArray();

        if (!targetAlreadyAssigned)
        {
            var add = await _userManager.AddToRoleAsync(user, targetRole);
            if (!add.Succeeded)
            {
                TempData["AdminError"] = string.Join(" ", add.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index), returnValues);
            }
        }

        if (removeRoles.Length > 0)
        {
            var remove = await _userManager.RemoveFromRolesAsync(user, removeRoles);
            if (!remove.Succeeded)
            {
                // Compensate when a newly-added target role cannot be made exclusive.
                if (!targetAlreadyAssigned)
                    await _userManager.RemoveFromRoleAsync(user, targetRole);

                TempData["AdminError"] = string.Join(" ", remove.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index), returnValues);
            }
        }

        if (!targetAlreadyAssigned || removeRoles.Length > 0)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        TempData["AdminSuccess"] = targetAlreadyAssigned && removeRoles.Length == 0
            ? $"{user.Email} is already {targetRole}."
            : $"{user.Email} is now {targetRole}.";
        return RedirectToAction(nameof(Index), returnValues);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string id, string? search, string? role, string? status, int pageNumber = 1)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (_userManager.GetUserId(User) == user.Id)
        {
            TempData["AdminError"] = "You cannot lock your own account from the Admin panel.";
            return RedirectToAction(nameof(Index), new { search, role, status, pageNumber });
        }

        var locked = await _userManager.IsLockedOutAsync(user);

        if (locked)
        {
            var unlockResult = await _userManager.SetLockoutEndDateAsync(user, null);
            if (!unlockResult.Succeeded)
            {
                TempData["AdminError"] = string.Join(" ", unlockResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index), new { search, role, status, pageNumber });
            }

            TempData["AdminSuccess"] = $"{user.Email} unlocked.";
        }
        else
        {
            var enableResult = await _userManager.SetLockoutEnabledAsync(user, true);
            if (!enableResult.Succeeded)
            {
                TempData["AdminError"] = string.Join(" ", enableResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index), new { search, role, status, pageNumber });
            }

            var lockResult = await _userManager.SetLockoutEndDateAsync(
                user,
                DateTimeOffset.UtcNow.AddYears(10));
            if (!lockResult.Succeeded)
            {
                TempData["AdminError"] = string.Join(" ", lockResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index), new { search, role, status, pageNumber });
            }

            await _userManager.UpdateSecurityStampAsync(user);

            TempData["AdminSuccess"] = $"{user.Email} locked.";
        }

        return RedirectToAction(nameof(Index), new { search, role, status, pageNumber });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, string? search, string? role, string? status, int pageNumber = 1)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (_userManager.GetUserId(User) == user.Id)
        {
            TempData["AdminError"] = "You cannot delete your own account from the Admin panel.";
            return RedirectToAction(nameof(Index), new { search, role, status, pageNumber });
        }

        var orderCount = await _context.Orders.CountAsync(o => o.ApplicationUserId == user.Id);
        if (orderCount > 0)
        {
            TempData["AdminError"] = "This user has order history and cannot be deleted. Lock the account instead.";
            return RedirectToAction(nameof(Index), new { search, role, status, pageNumber });
        }

        var supportHistoryCount = await _context.SupportTickets.CountAsync(t => t.CustomerUserId == user.Id) +
                                  await _context.SupportTicketMessages.CountAsync(m => m.SenderUserId == user.Id);
        if (supportHistoryCount > 0)
        {
            TempData["AdminError"] = "This user has support ticket history and cannot be deleted. Lock the account instead.";
            return RedirectToAction(nameof(Index), new { search, role, status, pageNumber });
        }

        var reviews = await _context.ProductReviews.Where(r => r.ApplicationUserId == user.Id).ToListAsync();
        var wishlist = await _context.WishlistItems.Where(w => w.ApplicationUserId == user.Id).ToListAsync();
        _context.ProductReviews.RemoveRange(reviews);
        _context.WishlistItems.RemoveRange(wishlist);
        await _context.SaveChangesAsync();

        var result = await _userManager.DeleteAsync(user);
        TempData[result.Succeeded ? "AdminSuccess" : "AdminError"] = result.Succeeded
            ? "User deleted."
            : string.Join(" ", result.Errors.Select(e => e.Description));

        return RedirectToAction(nameof(Index), new { search, role, status, pageNumber });
    }
}
