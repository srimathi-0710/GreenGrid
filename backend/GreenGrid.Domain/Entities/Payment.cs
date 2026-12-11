using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Domain.Entities;

public class Payment : BaseEntity
{
    [Required]
    [MaxLength(50)]
    public string PaymentReference { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string IdempotencyKey { get; set; } = string.Empty;

    public int SolarQuoteId { get; set; }
    public int CustomerId { get; set; }

    [Range(0.01, 10000000)]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(10)]
    public string Currency { get; set; } = "USD";

    [Required]
    [MaxLength(40)]
    public string PaymentMethod { get; set; } = "SimulatedCard";

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    [MaxLength(120)]
    public string? GatewayTransactionId { get; set; }

    [MaxLength(60)]
    public string? ReceiptNumber { get; set; }

    [MaxLength(500)]
    public string? FailureReason { get; set; }

    public DateTime? PaidAt { get; set; }

    public SolarQuote SolarQuote { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public Installation? Installation { get; set; }
}
