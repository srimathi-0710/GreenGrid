using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Domain.Entities;

public class SolarRequest : BaseEntity
{
    [Required]
    [MaxLength(40)]
    public string ApplicationNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }
    public int? AssignedEngineerId { get; set; }

    [Range(50, 100000)]
    public decimal RoofAreaSqFt { get; set; }

    [Range(1, 50)]
    public decimal CapacityKw { get; set; }

    [Required]
    [StringLength(200)]
    public string Location { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    public RoofDirection RoofDirection { get; set; } = RoofDirection.South;

    [StringLength(60)]
    public string RoofType { get; set; } = "Concrete Flat";

    [Range(0, 1000000)]
    public decimal MonthlyElectricityBill { get; set; }

    [Range(0, 100000)]
    public decimal MonthlyConsumptionKwh { get; set; }

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Submitted;

    [MaxLength(1000)]
    public string? Notes { get; set; }

    [MaxLength(2000)]
    public string? SupportingDocumentPaths { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }

    public Customer Customer { get; set; } = null!;
    public Engineer? AssignedEngineer { get; set; }
    public ICollection<Inspection> Inspections { get; set; } = new List<Inspection>();
    public ICollection<SolarQuote> Quotes { get; set; } = new List<SolarQuote>();
    public Installation? Installation { get; set; }
}
