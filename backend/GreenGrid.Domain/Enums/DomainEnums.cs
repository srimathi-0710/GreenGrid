namespace GreenGrid.Domain.Enums;

public enum UserRole
{
    Admin = 1,
    OfficeStaff = 2,
    Engineer = 3,
    Customer = 4
}

public enum RoofDirection
{
    North = 1,
    South = 2,
    East = 3,
    West = 4,
    SouthEast = 5,
    SouthWest = 6,
    Flat = 7
}

public enum ApplicationStatus
{
    Draft = 0,
    Submitted = 1,
    UnderReview = 2,
    EngineerAllocated = 3,
    InspectionScheduled = 4,
    InspectionCompleted = 5,
    Approved = 6,
    QuotationGenerated = 7,
    QuotationAccepted = 8,
    PaymentPending = 9,
    Paid = 10,
    InstallationScheduled = 11,
    InstallationInProgress = 12,
    Completed = 13,
    Rejected = 14,
    Cancelled = 15
}

public enum InspectionStatus
{
    Scheduled = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4,
    Rescheduled = 5
}

public enum QuoteStatus
{
    Draft = 1,
    PendingCustomerApproval = 2,
    Approved = 3,
    Rejected = 4,
    Expired = 5,
    Paid = 6
}

public enum PaymentStatus
{
    Pending = 1,
    Processing = 2,
    Succeeded = 3,
    Failed = 4,
    Refunded = 5
}

public enum InstallationStatus
{
    Scheduled = 1,
    SitePreparation = 2,
    MountingInProgress = 3,
    WiringAndInverter = 4,
    GridInspection = 5,
    Completed = 6,
    OnHold = 7
}

public enum NotificationType
{
    Info = 1,
    Success = 2,
    Warning = 3,
    Error = 4,
    MaintenanceReminder = 5
}
