// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using ShopProject.Web.Data;

namespace ShopProject.Web.Areas.Identity.Pages.Account.Manage;

public class DeletePersonalDataModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<DeletePersonalDataModel> _logger;
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _environment;

    public DeletePersonalDataModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<DeletePersonalDataModel> logger,
        ApplicationDbContext db,
        IWebHostEnvironment environment)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
        _db = db;
        _environment = environment;
    }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [BindProperty]
    public InputModel Input { get; set; } = default!;

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public class InputModel
    {
        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = default!;
    }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public bool RequirePassword { get; set; }

    public async Task<IActionResult> OnGet()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        RequirePassword = await _userManager.HasPasswordAsync(user);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        RequirePassword = await _userManager.HasPasswordAsync(user);
        if (RequirePassword)
        {
            if (!await _userManager.CheckPasswordAsync(user, Input.Password))
            {
                ModelState.AddModelError(string.Empty, "Incorrect password.");
                return Page();
            }
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var ownedTickets = await _db.SupportTickets
            .Where(t => t.CustomerUserId == user.Id)
            .ToListAsync();
        var ownedTicketIds = ownedTickets.Select(t => t.Id).ToArray();
        var attachmentFiles = await _db.SupportTicketAttachments
            .Where(a => a.Message != null && (ownedTicketIds.Contains(a.Message.SupportTicketId) || a.Message.SenderUserId == user.Id))
            .Select(a => a.StorageName).Distinct().ToListAsync();
        var authoredMessages = await _db.SupportTicketMessages
            .Where(m => m.SenderUserId == user.Id && !_db.SupportTickets.Any(t => t.Id == m.SupportTicketId && t.CustomerUserId == user.Id))
            .ToListAsync();
        var readStates = await _db.SupportTicketMessageReadStates.Where(s => s.UserId == user.Id).ToListAsync();
        _db.SupportTickets.RemoveRange(ownedTickets);
        _db.SupportTicketMessages.RemoveRange(authoredMessages);
        _db.SupportTicketMessageReadStates.RemoveRange(readStates);
        await _db.SaveChangesAsync();

        var result = await _userManager.DeleteAsync(user);
        var userId = await _userManager.GetUserIdAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Unexpected error occurred deleting user.");
        }

        await transaction.CommitAsync();

        var attachmentRoot = Path.Combine(_environment.ContentRootPath, "App_Data", "support-attachments");
        foreach (var storageName in attachmentFiles)
        {
            var stillReferenced = await _db.SupportTicketAttachments.AsNoTracking().AnyAsync(a => a.StorageName == storageName);
            if (!stillReferenced)
            {
                var path = Path.Combine(attachmentRoot, Path.GetFileName(storageName));
                try { System.IO.File.Delete(path); } catch (IOException) { }
            }
        }

        await _signInManager.SignOutAsync();

        _logger.LogInformation("User with ID '{UserId}' deleted themselves.", userId);

        return Redirect("~/");
    }
}
