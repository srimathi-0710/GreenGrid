using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Application.DTOs;

public class CreateSolarQuoteDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int SolarRequestId { get; set; }

    public int? InspectionId { get; set; }

    [Required]
    [Range(0.01, 10000000, ErrorMessage = "Base installation cost must be greater than zero.")]
    public decimal BaseInstallationCost { get; set; }

    [Range(0, 10000000)]
    public decimal EquipmentCost { get; set; }

    [Range(0, 10000000)]
    public decimal LaborCost { get; set; }

    [Range(0, 10000000)]
    public decimal GovernmentSubsidyAmount { get; set; }

    public int ValidDays { get; set; } = 30;
}

public class SolarQuoteDto
{
    public int Id { get; set; }
    public string QuoteNumber { get; set; } = string.Empty;
    public int SolarRequestId { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal CapacityKw { get; set; }
    public RoofDirection RoofDirection { get; set; }
    public int? InspectionId { get; set; }
    public int? RebateRuleId { get; set; }
    public decimal BaseInstallationCost { get; set; }
    public decimal EquipmentCost { get; set; }
    public decimal LaborCost { get; set; }
    public decimal GrossTotal { get; set; }
    public decimal GovernmentSubsidyAmount { get; set; }
    public decimal GreenRebatePercentage { get; set; }
    public decimal GreenRebateAmount { get; set; }
    public decimal FinalPayableAmount { get; set; }
    public decimal EstimatedAnnualSavings { get; set; }
    public decimal PaybackPeriodYears { get; set; }
    public string? AiExplanation { get; set; }
    public QuoteStatus Status { get; set; }
    public DateTime ValidUntil { get; set; }
    public DateTime? CustomerApprovedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateRebateRuleDto
{
    [Required]
    [StringLength(40, MinimumLength = 3)]
    public string RuleCode { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(0, 100)]
    public decimal MinCapacityKw { get; set; } = 5m;

    [Range(1, 500)]
    public decimal MaxCapacityKw { get; set; } = 50m;

    public RoofDirection? RequiredRoofDirection { get; set; }

    [Range(0, 100)]
    public decimal RebatePercentage { get; set; } = 18m;

    [Range(0, 1000000)]
    public decimal FixedSubsidyAmount { get; set; }

    public bool IsActive { get; set; } = true;
}

public class RebateRuleDto
{
    public int Id { get; set; }
    public string RuleCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal MinCapacityKw { get; set; }
    public decimal MaxCapacityKw { get; set; }
    public RoofDirection? RequiredRoofDirection { get; set; }
    public decimal RebatePercentage { get; set; }
    public decimal FixedSubsidyAmount { get; set; }
    public bool IsActive { get; set; }
    public DateTime EffectiveFrom { get; set; }
}
