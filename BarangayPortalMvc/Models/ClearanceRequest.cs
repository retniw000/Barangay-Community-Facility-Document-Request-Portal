using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangayPortalMvc.Models;

/// <summary>Where a request is in the workflow. Stored as a number in the database.</summary>
public enum RequestStatus
{
    Submitted = 0,
    [Display(Name = "Under review")] UnderReview = 1,
    [Display(Name = "For payment")] ForPayment = 2,
    Processing = 3,
    [Display(Name = "Ready for pickup")] ReadyForPickup = 4,
    Released = 5,
    Rejected = 6,
    Cancelled = 7
}

/// <summary>A resident's request for one document type. One request has many payment records.</summary>
public class ClearanceRequest
{
    public int Id { get; set; }

    [StringLength(12)]
    [Display(Name = "Request no.")]
    public string ReferenceNo { get; set; } = "";

    [Display(Name = "Resident")]
    public int ResidentId { get; set; }
    public Resident? Resident { get; set; }

    [Display(Name = "Document")]
    public int DocumentTypeId { get; set; }
    public DocumentType? DocumentType { get; set; }

    [Required, StringLength(100)]
    public string Purpose { get; set; } = "";

    [Range(1, 5)]
    public int Copies { get; set; } = 1;

    public RequestStatus Status { get; set; } = RequestStatus.Submitted;

    [StringLength(255)]
    public string? Remarks { get; set; }

    [Display(Name = "Filed")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Display(Name = "Last updated")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    [Display(Name = "Released")]
    public DateTime? ReleasedAt { get; set; }

    // One-to-many: payments made for this request
    public List<PaymentRecord> Payments { get; set; } = new();

    /// <summary>Fee × copies. Needs DocumentType loaded (Include).</summary>
    [NotMapped]
    [DataType(DataType.Currency)]
    [Display(Name = "Amount due")]
    public decimal AmountDue => (DocumentType?.Fee ?? 0) * Copies;

    [NotMapped]
    public bool IsOpen => Status is not (RequestStatus.Released or RequestStatus.Rejected or RequestStatus.Cancelled);

    [NotMapped]
    public bool HasPendingPayment => Payments.Any(p => p.Status == PaymentStatus.PendingVerification);
}
