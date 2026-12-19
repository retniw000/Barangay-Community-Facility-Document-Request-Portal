using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangayPortalMvc.Models;

/// <summary>A certificate or clearance the barangay issues. One document type has many requests.</summary>
public class DocumentType
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    [Display(Name = "Document")]
    public string Name { get; set; } = "";

    [StringLength(255)]
    public string? Description { get; set; }

    [Range(0, 99999)]
    [DataType(DataType.Currency)]
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Fee (₱)")]
    public decimal Fee { get; set; }

    [Range(0, 30)]
    [Display(Name = "Processing days")]
    public int ProcessingDays { get; set; }

    [Range(1, 24)]
    [Display(Name = "Valid for (months)")]
    public int ValidityMonths { get; set; } = 6;

    [StringLength(1000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Requirements (one per line)")]
    public string? Requirements { get; set; }

    [Display(Name = "Open for requests")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Last updated")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // One-to-many: every request for this document
    public List<ClearanceRequest> Requests { get; set; } = new();

    [NotMapped]
    public string[] RequirementList =>
        (Requirements ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
