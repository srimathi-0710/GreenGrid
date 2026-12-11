using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Application.DTOs;

public class CustomerSummaryDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string PropertyType { get; set; } = string.Empty;
    public int TotalApplications { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class EngineerSummaryDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string ServiceLocation { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public int MaxConcurrentInspections { get; set; }
    public int ActiveInspectionsCount { get; set; }
    public int YearsOfExperience { get; set; }
}

public class CreateEngineerDto
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Phone]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MaxLength(40)]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(60)]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string Specialization { get; set; } = "Residential & Commercial PV";

    [Required]
    [MaxLength(120)]
    public string ServiceLocation { get; set; } = string.Empty;

    [Range(1, 25)]
    public int MaxConcurrentInspections { get; set; } = 5;

    [Range(0, 60)]
    public int YearsOfExperience { get; set; } = 3;
}

public class UpdateEngineerAvailabilityDto
{
    public bool IsAvailable { get; set; }

    [Range(1, 25)]
    public int? MaxConcurrentInspections { get; set; }

    [MaxLength(120)]
    public string? ServiceLocation { get; set; }
}

public class AdminDashboardDto
{
    public int TotalCustomers { get; set; }
    public int TotalEngineers { get; set; }
    public int TotalApplications { get; set; }
    public int PendingApplications { get; set; }
    public int ScheduledInspections { get; set; }
    public int ActiveInstallations { get; set; }
    public int CompletedInstallations { get; set; }
    public decimal TotalPaymentsCollected { get; set; }
    public decimal TotalGreenRebateGranted { get; set; }
    public decimal TotalInstalledCapacityKw { get; set; }
    public IReadOnlyList<StatusCountDto> ApplicationsByStatus { get; set; } = Array.Empty<StatusCountDto>();
    public IReadOnlyList<SolarRequestDto> HighCapacityRequests { get; set; } = Array.Empty<SolarRequestDto>();
}

public class CustomerDashboardDto
{
    public int TotalApplications { get; set; }
    public int ActiveApplications { get; set; }
    public int PendingQuotes { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public decimal TotalRebateSavings { get; set; }
    public IReadOnlyList<SolarRequestDto> RecentApplications { get; set; } = Array.Empty<SolarRequestDto>();
    public IReadOnlyList<NotificationDto> UnreadNotifications { get; set; } = Array.Empty<NotificationDto>();
}

public class EngineerDashboardDto
{
    public int AssignedInspectionsCount { get; set; }
    public int CompletedInspectionsCount { get; set; }
    public int ActiveInstallationsCount { get; set; }
    public IReadOnlyList<InspectionDto> UpcomingInspections { get; set; } = Array.Empty<InspectionDto>();
    public IReadOnlyList<InstallationDto> AssignedInstallations { get; set; } = Array.Empty<InstallationDto>();
}

public class StaffDashboardDto
{
    public int UnassignedApplicationsCount { get; set; }
    public int PendingQuotationsCount { get; set; }
    public int ScheduledInspectionsCount { get; set; }
    public int PendingInstallationsCount { get; set; }
    public IReadOnlyList<SolarRequestDto> UnassignedApplications { get; set; } = Array.Empty<SolarRequestDto>();
}

public class StatusCountDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class NotificationDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public bool IsRead { get; set; }
    public string? RelatedEntityType { get; set; }
    public int? RelatedEntityId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditLogDto
{
    public int Id { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
