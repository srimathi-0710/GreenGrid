using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Delegates;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace GreenGrid.Application.Services;

public class PostApprovalPipeline : IPostApprovalPipeline
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailService _emailService;
    private readonly ILogger<PostApprovalPipeline> _logger;

    // Action<> delegate for status transition logging
    public Action<string, ApplicationStatus, ApplicationStatus> StatusTransitionLogger { get; }

    // Multicast delegate combining 3 post-approval handlers
    private readonly PostApprovalActionDelegate _postApprovalMulticast;

    public PostApprovalPipeline(
        IUnitOfWork unitOfWork,
        IEmailService emailService,
        ILogger<PostApprovalPipeline> logger)
    {
        _unitOfWork = unitOfWork;
        _emailService = emailService;
        _logger = logger;

        StatusTransitionLogger = (appNumber, oldStatus, newStatus) =>
            _logger.LogInformation(
                "Solar application {ApplicationNumber} transitioned from {OldStatus} to {NewStatus}.",
                appNumber,
                oldStatus,
                newStatus);

        _postApprovalMulticast = LogApproval;
        _postApprovalMulticast += TriggerApprovalNotification;
        _postApprovalMulticast += RecordApprovalAuditEvent;
    }

    public void ExecutePostApprovalActions(ApprovalEventContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _postApprovalMulticast.Invoke(context);
    }

    public void LogStatusTransition(string applicationNumber, ApplicationStatus oldStatus, ApplicationStatus newStatus)
    {
        StatusTransitionLogger.Invoke(applicationNumber, oldStatus, newStatus);
    }

    private void LogApproval(ApprovalEventContext ctx)
    {
        _logger.LogInformation(
            "Approved SolarRequest {ApplicationNumber} (ID: {RequestId}, Capacity: {CapacityKw} kW) by {ApprovedByEmail}.",
            ctx.ApplicationNumber,
            ctx.SolarRequestId,
            ctx.CapacityKw,
            ctx.ApprovedByEmail);
    }

    private void TriggerApprovalNotification(ApprovalEventContext ctx)
    {
        var notification = new Notification
        {
            UserId = ctx.CustomerUserId,
            Title = $"Application {ctx.ApplicationNumber} Approved",
            Message = $"Congratulations {ctx.CustomerName}! Your {ctx.CapacityKw} kW rooftop solar application has been approved. A quotation will follow shortly.",
            Type = NotificationType.Success,
            RelatedEntityType = nameof(SolarRequest),
            RelatedEntityId = ctx.SolarRequestId
        };

        _unitOfWork.Notifications.AddAsync(notification).GetAwaiter().GetResult();

        _emailService.QueueEmail(
            ctx.CustomerEmail,
            $"GreenGrid Solar — Application {ctx.ApplicationNumber} Approved",
            $"<h2>Application Approved</h2><p>Hello {ctx.CustomerName},</p><p>Your {ctx.CapacityKw} kW solar application (<strong>{ctx.ApplicationNumber}</strong>) has been approved on {ctx.OccurredAtUtc:yyyy-MM-dd HH:mm} UTC.</p>");
    }

    private void RecordApprovalAuditEvent(ApprovalEventContext ctx)
    {
        var audit = new AuditLog
        {
            UserId = ctx.ApprovedByUserId,
            UserEmail = ctx.ApprovedByEmail,
            Action = "ApproveSolarApplication",
            EntityName = nameof(SolarRequest),
            EntityId = ctx.SolarRequestId.ToString(),
            Details = $"Application {ctx.ApplicationNumber} ({ctx.CapacityKw} kW) approved for customer {ctx.CustomerEmail}.",
            Timestamp = ctx.OccurredAtUtc
        };

        _unitOfWork.AuditLogs.AddAsync(audit).GetAwaiter().GetResult();
    }
}
