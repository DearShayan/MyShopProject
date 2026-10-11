using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ShopProject.Web.Extensions;

public static class IdentityErrorMapper
{
    public static void AddToModelState(
        this ModelStateDictionary modelState,
        IEnumerable<IdentityError> errors,
        string prefix = "Input")
    {
        foreach (var error in errors)
        {
            var key = error.Code switch
            {
                "DuplicateUserName" or "DuplicateEmail" or "InvalidEmail" or "InvalidUserName"
                    => $"{prefix}.Email",
                "PasswordTooShort" or "PasswordRequiresNonAlphanumeric" or "PasswordRequiresDigit"
                    or "PasswordRequiresLower" or "PasswordRequiresUpper" or "PasswordRequiresUniqueChars"
                    or "PasswordMismatch"
                    => $"{prefix}.Password",
                _ => string.Empty
            };

            modelState.AddModelError(key, error.Description);
        }
    }
}
