using System.ComponentModel.DataAnnotations;
using ShopProject.Web.Data;

namespace ShopProject.Web.Models;

public class Order
{
    public int Id { get; set; }

    [Required]
    public string ApplicationUserId { get; set; } = string.Empty;

    public ApplicationUser? ApplicationUser { get; set; }

    [Required]
    [MaxLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string PostalCode { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    public decimal Subtotal { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Shipping { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Total { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = OrderStatuses.Pending;

    [Required]
    [MaxLength(30)]
    public string PaymentMethod { get; set; } = PaymentMethods.DemoCard;

    [Required]
    [MaxLength(30)]
    public string PaymentStatus { get; set; } = PaymentStatuses.Pending;

    [MaxLength(100)]
    public string? PaymentReference { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
