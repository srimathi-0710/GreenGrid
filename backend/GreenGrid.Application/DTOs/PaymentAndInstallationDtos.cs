using System.ComponentModel.DataAnnotations;
using GreenGrid.Application.Common;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Application.DTOs;

public class InitiatePaymentDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int SolarQuoteId { get; set; }

    [Required]
    [StringLength(40)]
    public string PaymentMethod { get; set; } = "SimulatedCard";

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string IdempotencyKey { get; set; } = string.Empty;

    public bool SimulateFailure { get; set; } = false;
}

public class PaymentDto
{
    public int Id { get; set; }
    public string PaymentReference { get; set; } = string.Empty;
    public int SolarQuoteId { get; set; }
    public string QuoteNumber { get; set; } = string.Empty;
    public string ApplicationNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string PaymentMethod { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }
    public string? GatewayTransactionId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? FailureReason { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PaymentReceiptDto
{
    public string ReceiptNumber { get; set; } = string.Empty;
    public string PaymentReference { get; set; } = string.Empty;
    public string GatewayTransactionId { get; set; } = string.Empty;
    public string ApplicationNumber { get; set; } = string.Empty;
    public string QuoteNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public decimal CapacityKw { get; set; }
    public decimal GrossTotal { get; set; }
    public decimal GovernmentSubsidyAmount { get; set; }
    public decimal GreenRebateAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime PaidAtUtc { get; set; }
}

public class ScheduleInstallationDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int SolarRequestId { get; set; }

    public int? EngineerId { get; set; }

    [Required]
    [FutureOrTodayDate]
    public DateTime ScheduledStartDate { get; set; }

    [Required]
    [FutureOrTodayDate]
    public DateTime EstimatedCompletionDate { get; set; }

    [MaxLength(1000)]
    public string? MilestoneNotes { get; set; }
}

public class UpdateInstallationProgressDto
{
    [Required]
    public InstallationStatus Status { get; set; }

    [Range(0, 100)]
    public int ProgressPercentage { get; set; }

    [MaxLength(2000)]
    public string? MilestoneNotes { get; set; }
}

public class InstallationDto
{
    public int Id { get; set; }
    public int SolarRequestId { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public decimal CapacityKw { get; set; }
    public int? EngineerId { get; set; }
    public string? EngineerName { get; set; }
    public int PaymentId { get; set; }
    public DateTime ScheduledStartDate { get; set; }
    public DateTime EstimatedCompletionDate { get; set; }
    public DateTime? ActualCompletionDate { get; set; }
    public InstallationStatus Status { get; set; }
    public int ProgressPercentage { get; set; }
    public string? MilestoneNotes { get; set; }
    public string QrVerificationCode { get; set; } = string.Empty;
    public string? QrCodeSvg { get; set; }
    public DateTime? MaintenanceReminderDate { get; set; }
    public DateTime CreatedAt { get; set; }
}
