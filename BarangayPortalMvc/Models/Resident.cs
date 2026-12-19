using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangayPortalMvc.Models;

/// <summary>A person who lives in the barangay. One resident has many document requests.</summary>
public class Resident : IValidatableObject
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [StringLength(60)]
    [Display(Name = "Middle name")]
    public string? MiddleName { get; set; }

    [Required, StringLength(60)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = "";

    [DataType(DataType.Date)]
    [Display(Name = "Birth date")]
    public DateTime BirthDate { get; set; } = DateTime.Today.AddYears(-18);

    [Required, StringLength(10)]
    public string Sex { get; set; } = "";

    [Required, StringLength(20)]
    [Display(Name = "Civil status")]
    public string CivilStatus { get; set; } = "";

    [Required, StringLength(150)]
    [Display(Name = "House no. and street")]
    public string Address { get; set; } = "";

    [Required, StringLength(20)]
    public string Purok { get; set; } = "";

    [StringLength(11)]
    [RegularExpression(@"^09\d{9}$", ErrorMessage = "Use 11 digits starting with 09, e.g. 09171234567.")]
    [Display(Name = "Contact number")]
    public string? ContactNumber { get; set; }

    [Range(1900, 2100)]
    [Display(Name = "Resident since")]
    public int ResidentSinceYear { get; set; } = DateTime.Today.Year;

    [Display(Name = "Registered voter")]
    public bool IsVoter { get; set; }

    [Display(Name = "Added")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Display(Name = "Last updated")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // One-to-many: the requests this resident has filed
    public List<ClearanceRequest> Requests { get; set; } = new();

    [NotMapped]
    [Display(Name = "Name")]
    public string FullName =>
        string.IsNullOrWhiteSpace(MiddleName) ? $"{FirstName} {LastName}" : $"{FirstName} {MiddleName![0]}. {LastName}";

    [NotMapped]
    public int Age
    {
        get
        {
            var today = DateTime.Today;
            int age = today.Year - BirthDate.Year;
            if (BirthDate.Date > today.AddYears(-age)) age--;
            return age;
        }
    }

    /// <summary>Checks that need more than one field; runs on the server with the annotations above.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate.Date > DateTime.Today)
            yield return new ValidationResult("Birth date can't be in the future.", new[] { nameof(BirthDate) });
        if (BirthDate.Year < 1900)
            yield return new ValidationResult("Enter a real birth date.", new[] { nameof(BirthDate) });
        if (ResidentSinceYear < BirthDate.Year || ResidentSinceYear > DateTime.Today.Year)
            yield return new ValidationResult(
                $"Must be between {BirthDate.Year} and {DateTime.Today.Year}.", new[] { nameof(ResidentSinceYear) });
    }
}
