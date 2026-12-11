using GreenGrid.Domain.Enums;

namespace GreenGrid.Domain.Delegates;

/// <summary>
/// Custom delegate used to calculate Green Rebate eligibility and rebate percentage/amount.
/// </summary>
public delegate RebateEvaluationResult SolarRebateCalculatorDelegate(
    decimal capacityKw,
    RoofDirection roofDirection,
    decimal grossInstallationCost);

/// <summary>
/// Multicast-compatible delegate for executing post-approval actions
/// (e.g., logging approval, triggering notifications, recording audit events).
/// </summary>
public delegate void PostApprovalActionDelegate(ApprovalEventContext context);

public sealed record RebateEvaluationResult(
    bool IsEligible,
    decimal RebatePercentage,
    decimal RebateAmount,
    string RuleApplied,
    string Reason);

public sealed record ApprovalEventContext(
    int SolarRequestId,
    string ApplicationNumber,
    int CustomerUserId,
    string CustomerEmail,
    string CustomerName,
    int ApprovedByUserId,
    string ApprovedByEmail,
    decimal CapacityKw,
    DateTime OccurredAtUtc);
