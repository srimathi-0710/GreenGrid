using System.ComponentModel.DataAnnotations;
using GreenGrid.Application.Common;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Application.DTOs;

public class ScheduleInspectionDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int SolarRequestId { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int EngineerId { get; set; }

    [Required]
    [FutureOrTodayDate]
    public DateTime ScheduledDate { get; set; }

    [Required]
    [RegularExpression(@"^\d{2}:\d{2}-\d{2}:\d{2}$", ErrorMessage = "Time slot must follow HH:mm-HH:mm format (e.g., 10:00-12:00).")]
    public string ScheduledTimeSlot { get; set; } = "10:00-12:00";
}

public class UpdateInspectionStatusDto
{
    [Required]
    public InspectionStatus Status { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class SubmitInspectionReportDto
{
    [Required]
    [StringLength(40)]
    public string RoofSuitability { get; set; } = "Excellent";

    [Range(0, 100)]
    public decimal ShadingFactorPercent { get; set; }

    [Required]
    [StringLength(120, MinimumLength = 3)]
    public string RecommendedPanelType { get; set; } = "Monocrystalline PERC 550W";

    [Required]
    [Range(1, 50)]
    public decimal RecommendedCapacityKw { get; set; }

    [MaxLength(1000)]
    public string? StructuralNotes { get; set; }

    [Required]
    [StringLength(2000, MinimumLength = 10)]
    public string Findings { get; set; } = string.Empty;

    public List<string> PhotoUrls { get; set; } = new();
}

public class InspectionDto
{
    public int Id { get; set; }
    public int SolarRequestId { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public int EngineerId { get; set; }
    public string EngineerName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal RequestedCapacityKw { get; set; }
    public decimal RoofAreaSqFt { get; set; }
    public RoofDirection RoofDirection { get; set; }
    public DateTime ScheduledDate { get; set; }
    public string ScheduledTimeSlot { get; set; } = string.Empty;
    public InspectionStatus Status { get; set; }
    public string RoofSuitability { get; set; } = string.Empty;
    public decimal ShadingFactorPercent { get; set; }
    public string? RecommendedPanelType { get; set; }
    public decimal? RecommendedCapacityKw { get; set; }
    public string? StructuralNotes { get; set; }
    public string? Findings { get; set; }
    public IReadOnlyList<string> PhotoUrls { get; set; } = Array.Empty<string>();
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
