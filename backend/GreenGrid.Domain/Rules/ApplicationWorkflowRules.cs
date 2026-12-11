using GreenGrid.Domain.Enums;

namespace GreenGrid.Domain.Rules;

/// <summary>
/// Centralizes valid application status transitions across the GreenGrid Solar workflow.
/// </summary>
public static class ApplicationWorkflowRules
{
    private static readonly IReadOnlyDictionary<ApplicationStatus, ApplicationStatus[]> AllowedTransitions =
        new Dictionary<ApplicationStatus, ApplicationStatus[]>
        {
            [ApplicationStatus.Draft] = [ApplicationStatus.Submitted, ApplicationStatus.Cancelled],
            [ApplicationStatus.Submitted] = [ApplicationStatus.UnderReview, ApplicationStatus.EngineerAllocated, ApplicationStatus.Rejected, ApplicationStatus.Cancelled],
            [ApplicationStatus.UnderReview] = [ApplicationStatus.EngineerAllocated, ApplicationStatus.Rejected, ApplicationStatus.Cancelled],
            [ApplicationStatus.EngineerAllocated] = [ApplicationStatus.InspectionScheduled, ApplicationStatus.EngineerAllocated, ApplicationStatus.Rejected, ApplicationStatus.Cancelled],
            [ApplicationStatus.InspectionScheduled] = [ApplicationStatus.InspectionCompleted, ApplicationStatus.InspectionScheduled, ApplicationStatus.Rejected, ApplicationStatus.Cancelled],
            [ApplicationStatus.InspectionCompleted] = [ApplicationStatus.Approved, ApplicationStatus.QuotationGenerated, ApplicationStatus.Rejected],
            [ApplicationStatus.Approved] = [ApplicationStatus.QuotationGenerated, ApplicationStatus.Rejected],
            [ApplicationStatus.QuotationGenerated] = [ApplicationStatus.QuotationAccepted, ApplicationStatus.Rejected, ApplicationStatus.Cancelled],
            [ApplicationStatus.QuotationAccepted] = [ApplicationStatus.PaymentPending, ApplicationStatus.Paid, ApplicationStatus.Cancelled],
            [ApplicationStatus.PaymentPending] = [ApplicationStatus.Paid, ApplicationStatus.QuotationAccepted, ApplicationStatus.Cancelled],
            [ApplicationStatus.Paid] = [ApplicationStatus.InstallationScheduled, ApplicationStatus.InstallationInProgress],
            [ApplicationStatus.InstallationScheduled] = [ApplicationStatus.InstallationInProgress, ApplicationStatus.Completed],
            [ApplicationStatus.InstallationInProgress] = [ApplicationStatus.Completed],
            [ApplicationStatus.Completed] = [],
            [ApplicationStatus.Rejected] = [],
            [ApplicationStatus.Cancelled] = []
        };

    public static bool CanTransition(ApplicationStatus current, ApplicationStatus next)
    {
        if (current == next)
        {
            return true;
        }

        return AllowedTransitions.TryGetValue(current, out var targets) && targets.Contains(next);
    }

    public static IReadOnlyCollection<ApplicationStatus> GetAllowedTransitions(ApplicationStatus current)
    {
        return AllowedTransitions.TryGetValue(current, out var targets)
            ? targets
            : Array.Empty<ApplicationStatus>();
    }
}
