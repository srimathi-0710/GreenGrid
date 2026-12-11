namespace GreenGrid.Application.DTOs;

public class SolarApplicationFullReportDto
{
    public int SolarRequestId { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal CapacityKw { get; set; }
    public string RoofDirection { get; set; } = string.Empty;
    public string ApplicationStatus { get; set; } = string.Empty;
    public string? EngineerName { get; set; }
    public string? EngineerCode { get; set; }
    public DateTime? InspectionDate { get; set; }
    public string? InspectionStatus { get; set; }
    public string? RecommendedPanelType { get; set; }
    public string? QuoteNumber { get; set; }
    public decimal? GrossTotal { get; set; }
    public decimal? GreenRebateAmount { get; set; }
    public decimal? FinalPayableAmount { get; set; }
    public decimal? SqlComputedGreenRebate { get; set; }
}
