using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Domain.Entities;

public class RebateRule : BaseEntity
{
    [Required]
    [MaxLength(40)]
    public string RuleCode { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(0, 100)]
    public decimal MinCapacityKw { get; set; } = 5m;

    [Range(1, 500)]
    public decimal MaxCapacityKw { get; set; } = 50m;

    public RoofDirection? RequiredRoofDirection { get; set; } = RoofDirection.South;

    [Range(0, 100)]
    public decimal RebatePercentage { get; set; } = 18m;

    [Range(0, 1000000)]
    public decimal FixedSubsidyAmount { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveTo { get; set; }

    public ICollection<SolarQuote> Quotes { get; set; } = new List<SolarQuote>();
}
