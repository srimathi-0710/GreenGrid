using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Domain.Entities;

public class SolarQuote : BaseEntity
{
    [Required]
    [MaxLength(40)]
    public string QuoteNumber { get; set; } = string.Empty;

    public int SolarRequestId { get; set; }
    public int? InspectionId { get; set; }
    public int? RebateRuleId { get; set; }

    [Range(0.01, 10000000)]
    public decimal BaseInstallationCost { get; set; }

    [Range(0, 10000000)]
    public decimal EquipmentCost { get; set; }

    [Range(0, 10000000)]
    public decimal LaborCost { get; set; }

    [Range(0.01, 10000000)]
    public decimal GrossTotal { get; set; }

    [Range(0, 10000000)]
    public decimal GovernmentSubsidyAmount { get; set; }

    [Range(0, 100)]
    public decimal GreenRebatePercentage { get; set; }

    [Range(0, 10000000)]
    public decimal GreenRebateAmount { get; set; }

    [Range(0, 10000000)]
    public decimal FinalPayableAmount { get; set; }

    [Range(0, 10000000)]
    public decimal EstimatedAnnualSavings { get; set; }

    [Range(0, 50)]
    public decimal PaybackPeriodYears { get; set; }

    [MaxLength(4000)]
    public string? AiExplanation { get; set; }

    public QuoteStatus Status { get; set; } = QuoteStatus.PendingCustomerApproval;
    public DateTime ValidUntil { get; set; } = DateTime.UtcNow.AddDays(30);
    public DateTime? CustomerApprovedAt { get; set; }

    public SolarRequest SolarRequest { get; set; } = null!;
    public Inspection? Inspection { get; set; }
    public RebateRule? RebateRule { get; set; }
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
