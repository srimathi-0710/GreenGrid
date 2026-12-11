using System.ComponentModel.DataAnnotations;
using GreenGrid.Application.Common;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Application.DTOs;

public class CreateSolarRequestDto
{
    [Required]
    [Range(50, 100000, ErrorMessage = "Roof area must be between 50 and 100,000 sq ft.")]
    public decimal RoofAreaSqFt { get; set; }

    [Required]
    [Range(1, 50, ErrorMessage = "Solar capacity must be between 1 and 50 kW.")]
    public decimal CapacityKw { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 5)]
    public string Location { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    [Required]
    [ValidRoofDirection]
    public RoofDirection RoofDirection { get; set; } = RoofDirection.South;

    [Required]
    [StringLength(60)]
    public string RoofType { get; set; } = "Concrete Flat";

    [Range(0, 1000000)]
    public decimal MonthlyElectricityBill { get; set; }

    [Range(0, 100000)]
    public decimal MonthlyConsumptionKwh { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public bool SubmitImmediately { get; set; } = true;
}

public class SolarRequestFilterQuery : PaginationQuery
{
    public ApplicationStatus? Status { get; set; }
    public decimal? MinCapacityKw { get; set; }
    public string? City { get; set; }
}

public class SolarRequestDto
{
    public int Id { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public int? AssignedEngineerId { get; set; }
    public string? AssignedEngineerName { get; set; }
    public string? AssignedEngineerCode { get; set; }
    public decimal RoofAreaSqFt { get; set; }
    public decimal CapacityKw { get; set; }
    public string Location { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public RoofDirection RoofDirection { get; set; }
    public string RoofType { get; set; } = string.Empty;
    public decimal MonthlyElectricityBill { get; set; }
    public decimal MonthlyConsumptionKwh { get; set; }
    public ApplicationStatus Status { get; set; }
    public string? Notes { get; set; }
    public IReadOnlyList<string> SupportingDocuments { get; set; } = Array.Empty<string>();
    public string? RejectionReason { get; set; }
    public bool IsGreenRebateEligible { get; set; }
    public decimal EstimatedGreenRebatePercentage { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AllocateEngineerDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int SolarRequestId { get; set; }

    public int? EngineerId { get; set; }
    public bool AutoAllocate { get; set; }
}

public class UpdateApplicationStatusDto
{
    [Required]
    public ApplicationStatus NewStatus { get; set; }

    [MaxLength(500)]
    public string? ReasonOrNotes { get; set; }
}

public class RejectApplicationDto
{
    [Required]
    [StringLength(500, MinimumLength = 5)]
    public string Reason { get; set; } = string.Empty;
}

public class SolarSavingsPredictionRequest
{
    [Range(1, 50)]
    public decimal CapacityKw { get; set; }

    [Range(50, 20000)]
    public decimal MonthlyConsumptionKwh { get; set; }

    [Range(0.01, 50)]
    public decimal TariffPerKwh { get; set; } = 0.16m;

    [ValidRoofDirection]
    public RoofDirection RoofDirection { get; set; } = RoofDirection.South;
}

public class SolarSavingsPredictionResponse
{
    public decimal CapacityKw { get; set; }
    public decimal EstimatedMonthlyGenerationKwh { get; set; }
    public decimal EstimatedAnnualGenerationKwh { get; set; }
    public decimal EstimatedMonthlySavings { get; set; }
    public decimal EstimatedAnnualSavings { get; set; }
    public decimal EstimatedGrossCost { get; set; }
    public decimal EstimatedGreenRebate { get; set; }
    public decimal EstimatedNetCost { get; set; }
    public decimal EstimatedPaybackYears { get; set; }
    public decimal AnnualCo2OffsetKg { get; set; }
}
