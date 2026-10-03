using System.ComponentModel.DataAnnotations;

namespace ShopProject.Web.Models;

public class CheckoutViewModel : IValidatableObject
{
    [Required]
    [MaxLength(100)]
    [Display(Name = "Full Name")]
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
    [Display(Name = "Postal Code")]
    public string PostalCode { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Payment Method")]
    public string PaymentMethod { get; set; } = PaymentMethods.DemoCard;

    [Display(Name = "Demo Payment Confirmation")]
    public bool ConfirmDemoPayment { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!PaymentMethods.IsValid(PaymentMethod))
        {
            yield return new ValidationResult(
                "Please select a valid payment method.",
                [nameof(PaymentMethod)]);
        }

        if (string.Equals(PaymentMethod, PaymentMethods.DemoCard, StringComparison.OrdinalIgnoreCase) &&
            !ConfirmDemoPayment)
        {
            yield return new ValidationResult(
                "Please confirm the demo payment to continue.",
                [nameof(ConfirmDemoPayment)]);
        }
    }
}
