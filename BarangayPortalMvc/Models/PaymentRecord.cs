using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangayPortalMvc.Models;

public enum PaymentMethod
{
    Cash = 0,
    GCash = 1,
    Maya = 2
}

public enum PaymentStatus
{
    [Display(Name = "To verify")] PendingVerification = 0,
    Paid = 1,
    [Display(Name = "Not received")] Rejected = 2,
    [Display(Name = "Free")] Waived = 3
}

/// <summary>A payment for a request: cash at the window, GCash/Maya (checked by staff), or waived for free documents.</summary>
public class PaymentRecord
{
    public int Id { get; set; }

    [Display(Name = "Request")]
    public int ClearanceRequestId { get; set; }
    public ClearanceRequest? ClearanceRequest { get; set; }

    [Range(0, 999999)]
    [DataType(DataType.Currency)]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    [StringLength(20)]
    [RegularExpression(@"^\d{8,20}$", ErrorMessage = "Enter the 8 to 20 digit reference number.")]
    [Display(Name = "GCash/Maya reference no.")]
    public string? ReferenceNo { get; set; }

    [StringLength(10)]
    [Display(Name = "OR no.")]
    public string? OrNumber { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.PendingVerification;

    [Display(Name = "Date paid")]
    public DateTime PaidAt { get; set; } = DateTime.Now;

    [StringLength(60)]
    [Display(Name = "Checked by")]
    public string? VerifiedBy { get; set; }
}
