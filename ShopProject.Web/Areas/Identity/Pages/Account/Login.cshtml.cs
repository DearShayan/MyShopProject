
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using ShopProject.Web.Data;

namespace ShopProject.Web.Areas.Identity.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<LoginModel> _logger;
    private readonly ShopProject.Web.Services.Recaptcha.IRecaptchaService _recaptcha;

    public LoginModel(
        SignInManager<ApplicationUser> signInManager,
        ILogger<LoginModel> logger,
        ShopProject.Web.Services.Recaptcha.IRecaptchaService recaptcha)
    {
        _signInManager = signInManager;
        _logger = logger;
        _recaptcha = recaptcha;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public IList<AuthenticationScheme>? ExternalLogins { get; set; }

    public string? ReturnUrl { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = default!;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = default!;

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        if (!string.IsNullOrEmpty(ErrorMessage))
        {
            ModelState.AddModelError(string.Empty, ErrorMessage);
        }

        returnUrl ??= Url.Content("~/");

        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");

        ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

        if (ModelState.IsValid)
        {
            var token = Request.Form["g-recaptcha-response"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(token))
            {
                ModelState.AddModelError(string.Empty, "Please complete the reCAPTCHA verification.");
                return Page();
            }

            if (!await _recaptcha.VerifyAsync(
                    token,
                    HttpContext.Connection.RemoteIpAddress?.ToString()))
            {
                ModelState.AddModelError(string.Empty, "reCAPTCHA validation failed. Please try again.");
                return Page();
            }

            // The form asks for an email address. Resolve it as an email first so
            // accounts whose username differs from their email can still sign in.
            var user = await _signInManager.UserManager.FindByEmailAsync(Input.Email);
            var hasPasswordHash = user?.PasswordHash is not null;
            var isLockedOutBeforePasswordCheck = user is not null
                && await _signInManager.UserManager.IsLockedOutAsync(user);
            var passwordVerification = user is not null && hasPasswordHash && !isLockedOutBeforePasswordCheck
                ? _signInManager.UserManager.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash!, Input.Password)
                : PasswordVerificationResult.Failed;
            var passwordCheckPassed = passwordVerification is PasswordVerificationResult.Success
                or PasswordVerificationResult.SuccessRehashNeeded;

            _logger.LogInformation(
                "Password sign-in diagnostic: UserFoundByEmail={UserFoundByEmail}, HasPasswordHash={HasPasswordHash}, IsLockedOutBeforePasswordCheck={IsLockedOutBeforePasswordCheck}, PasswordCheckPassed={PasswordCheckPassed}",
                user is not null,
                hasPasswordHash,
                isLockedOutBeforePasswordCheck,
                passwordCheckPassed);

            var result = user is null
                ? Microsoft.AspNetCore.Identity.SignInResult.Failed
                : await _signInManager.PasswordSignInAsync(
                    user,
                    Input.Password,
                    Input.RememberMe,
                    lockoutOnFailure: true);

            _logger.LogInformation(
                "Password sign-in result: Succeeded={Succeeded}, IsLockedOut={IsLockedOut}, IsNotAllowed={IsNotAllowed}, RequiresTwoFactor={RequiresTwoFactor}",
                result.Succeeded,
                result.IsLockedOut,
                result.IsNotAllowed,
                result.RequiresTwoFactor);

            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in.");
                return LocalRedirect(returnUrl);
            }

            if (result.RequiresTwoFactor)
            {
                return RedirectToPage(
                    "./LoginWith2fa",
                    new { ReturnUrl = returnUrl, RememberMe = Input.RememberMe });
            }

            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out.");
                return RedirectToPage("./Lockout");
            }

            if (result.IsNotAllowed)
            {
                ModelState.AddModelError(string.Empty, "Please confirm your email address before signing in.");
                return Page();
            }

            ModelState.AddModelError("Input.Password", "Invalid email or password.");
            return Page();
        }

        return Page();
    }
}
