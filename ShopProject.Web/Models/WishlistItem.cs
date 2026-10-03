using System.ComponentModel.DataAnnotations;
using ShopProject.Web.Data;

namespace ShopProject.Web.Models;

public class WishlistItem
{
    public int Id { get; set; }

    [Required]
    public string ApplicationUserId { get; set; } = string.Empty;

    public ApplicationUser? ApplicationUser { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
