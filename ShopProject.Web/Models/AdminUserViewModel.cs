namespace ShopProject.Web.Models;

public class AdminUserViewModel
{
    public string Id { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? UserName { get; init; }
    public string? PhoneNumber { get; init; }
    public bool EmailConfirmed { get; init; }
    public bool IsLockedOut { get; init; }
    public DateTimeOffset? LockoutEnd { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();
    public int OrderCount { get; init; }
}

public class AdminUsersViewModel
{
    public IReadOnlyList<AdminUserViewModel> Users { get; init; } = Array.Empty<AdminUserViewModel>();
    public string? Search { get; init; }
    public string? Role { get; init; }
    public string? Status { get; init; }
    public int TotalUsers { get; init; }
    public int AdminUsers { get; init; }
    public int CustomerUsers { get; init; }
    public int LockedUsers { get; init; }
    public ShopProject.Web.Models.PaginationInfo Pagination { get; init; } = new();
}

public class CreateUserViewModel
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.EmailAddress]
    [System.ComponentModel.DataAnnotations.MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MinLength(6)]
    [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.Compare(nameof(Password))]
    [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    public string Role { get; set; } = "Customer";
}
