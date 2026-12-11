using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Domain.Entities;

public class Inspection : BaseEntity
{
    public int SolarRequestId { get; set; }
    public int EngineerId { get; set; }

    public DateTime ScheduledDate { get; set; }

    [Required]
    [MaxLength(40)]
    public string ScheduledTimeSlot { get; set; } = "10:00-12:00";

    public InspectionStatus Status { get; set; } = InspectionStatus.Scheduled;

    [MaxLength(40)]
    public string RoofSuitability { get; set; } = "Pending";

    [Range(0, 100)]
    public decimal ShadingFactorPercent { get; set; }

    [MaxLength(120)]
    public string? RecommendedPanelType { get; set; }

    [Range(0, 50)]
    public decimal? RecommendedCapacityKw { get; set; }

    [MaxLength(1000)]
    public string? StructuralNotes { get; set; }

    [MaxLength(2000)]
    public string? Findings { get; set; }

    [MaxLength(2000)]
    public string? PhotoUrls { get; set; }

    public DateTime? CompletedAt { get; set; }

    public SolarRequest SolarRequest { get; set; } = null!;
    public Engineer Engineer { get; set; } = null!;
    public ICollection<SolarQuote> Quotes { get; set; } = new List<SolarQuote>();
}
