using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Domain.Entities;

public class Installation : BaseEntity
{
    public int SolarRequestId { get; set; }
    public int? EngineerId { get; set; }
    public int PaymentId { get; set; }

    public DateTime ScheduledStartDate { get; set; }
    public DateTime EstimatedCompletionDate { get; set; }
    public DateTime? ActualCompletionDate { get; set; }

    public InstallationStatus Status { get; set; } = InstallationStatus.Scheduled;

    [Range(0, 100)]
    public int ProgressPercentage { get; set; }

    [MaxLength(2000)]
    public string? MilestoneNotes { get; set; }

    [Required]
    [MaxLength(120)]
    public string QrVerificationCode { get; set; } = string.Empty;

    public DateTime? MaintenanceReminderDate { get; set; }

    public SolarRequest SolarRequest { get; set; } = null!;
    public Engineer? Engineer { get; set; }
    public Payment Payment { get; set; } = null!;
}
