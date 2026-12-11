using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Domain.Interfaces;
using GreenGrid.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentGateway _gateway;
    private readonly IPostApprovalPipeline _pipeline;
    private readonly IEmailService _emailService;

    public PaymentService(
        IUnitOfWork unitOfWork,
        IPaymentGateway gateway,
        IPostApprovalPipeline pipeline,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _gateway = gateway;
        _pipeline = pipeline;
        _emailService = emailService;
    }

    public async Task<PaymentDto> ProcessPaymentAsync(int customerUserId, InitiatePaymentDto dto, CancellationToken cancellationToken = default)
    {
        // Idempotency protection against duplicate payments
        var existingByKey = await _unitOfWork.Payments.Query()
            .AsNoTracking()
            .Include(p => p.SolarQuote).ThenInclude(q => q.SolarRequest)
            .Include(p => p.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(p => p.IdempotencyKey == dto.IdempotencyKey, cancellationToken);

        if (existingByKey is not null)
        {
            if (existingByKey.Customer.UserId != customerUserId)
            {
                throw new ForbiddenAccessException("Idempotency key belongs to another customer.");
            }
            return MapToDto(existingByKey);
        }

        var quote = await _unitOfWork.SolarQuotes.Query()
            .Include(q => q.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(q => q.Id == dto.SolarQuoteId, cancellationToken)
            ?? throw new NotFoundException($"Quotation #{dto.SolarQuoteId} was not found.");

        if (quote.SolarRequest.Customer.UserId != customerUserId)
        {
            throw new ForbiddenAccessException("You can only pay for your own solar quotations.");
        }

        if (quote.Status == QuoteStatus.Paid)
        {
            throw new ConflictException("This quotation has already been paid.");
        }

        if (quote.Status != QuoteStatus.Approved)
        {
            throw new BusinessValidationException("A customer cannot pay an unapproved quotation. Please approve the quotation first.");
        }

        // Server calculates final payable amount; never trust client amounts
        var payableAmount = quote.FinalPayableAmount;
        if (payableAmount <= 0)
        {
            throw new BusinessValidationException("Final payable amount must be greater than zero.");
        }

        var paymentRef = $"PAY-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        var payment = new Payment
        {
            PaymentReference = paymentRef,
            IdempotencyKey = dto.IdempotencyKey.Trim(),
            SolarQuoteId = quote.Id,
            CustomerId = quote.SolarRequest.CustomerId,
            Amount = payableAmount,
            Currency = "USD",
            PaymentMethod = dto.PaymentMethod.Trim(),
            Status = PaymentStatus.Pending
        };

        await _unitOfWork.Payments.AddAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Execute payment through gateway abstraction
        payment.Status = PaymentStatus.Processing;
        var gatewayResult = await _gateway.ChargeAsync(
            paymentRef,
            payableAmount,
            payment.Currency,
            payment.PaymentMethod,
            dto.SimulateFailure,
            cancellationToken);

        if (gatewayResult.Success)
        {
            payment.Status = PaymentStatus.Succeeded;
            payment.GatewayTransactionId = gatewayResult.TransactionId;
            payment.ReceiptNumber = $"RCP-{DateTime.UtcNow:yyyyMMdd}-{payment.Id:D5}";
            payment.PaidAt = DateTime.UtcNow;

            quote.Status = QuoteStatus.Paid;
            _unitOfWork.SolarQuotes.Update(quote);

            var oldStatus = quote.SolarRequest.Status;
            if (ApplicationWorkflowRules.CanTransition(oldStatus, ApplicationStatus.Paid))
            {
                quote.SolarRequest.Status = ApplicationStatus.Paid;
                _unitOfWork.SolarRequests.Update(quote.SolarRequest);
                _pipeline.LogStatusTransition(quote.SolarRequest.ApplicationNumber, oldStatus, ApplicationStatus.Paid);
            }

            await _unitOfWork.Notifications.AddAsync(new Notification
            {
                UserId = customerUserId,
                Title = $"Payment Confirmed ({payment.ReceiptNumber})",
                Message = $"Payment of ${payableAmount:N2} for quote {quote.QuoteNumber} succeeded.",
                Type = NotificationType.Success,
                RelatedEntityType = nameof(Payment),
                RelatedEntityId = payment.Id
            }, cancellationToken);

            _emailService.QueueEmail(
                quote.SolarRequest.Customer.User.Email,
                $"GreenGrid Solar — Payment Receipt {payment.ReceiptNumber}",
                $"<h2>Payment Confirmed</h2><p>Receipt: <strong>{payment.ReceiptNumber}</strong></p><p>Amount Paid: <strong>${payableAmount:N2}</strong></p><p>Quote: {quote.QuoteNumber} ({quote.SolarRequest.ApplicationNumber})</p>");
        }
        else
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = gatewayResult.FailureReason ?? "Gateway declined transaction.";
        }

        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = customerUserId,
            UserEmail = quote.SolarRequest.Customer.User.Email,
            Action = "ProcessPayment",
            EntityName = nameof(Payment),
            EntityId = payment.PaymentReference,
            Details = $"Payment {payment.Status} for quote {quote.QuoteNumber}: ${payableAmount:N2}."
        }, cancellationToken);

        _unitOfWork.Payments.Update(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(payment);
    }

    public async Task<IReadOnlyList<PaymentDto>> GetPaymentsAsync(int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var query = _unitOfWork.Payments.Query()
            .AsNoTracking()
            .Include(p => p.SolarQuote).ThenInclude(q => q.SolarRequest)
            .Include(p => p.Customer).ThenInclude(c => c.User)
            .AsQueryable();

        if (role == UserRole.Customer)
        {
            query = query.Where(p => p.Customer.UserId == userId);
        }

        var items = await query.OrderByDescending(p => p.CreatedAt).ToListAsync(cancellationToken);
        return items.Select(MapToDto).ToList();
    }

    public async Task<PaymentReceiptDto> GetReceiptAsync(int paymentId, int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var payment = await _unitOfWork.Payments.Query()
            .AsNoTracking()
            .Include(p => p.SolarQuote).ThenInclude(q => q.SolarRequest)
            .Include(p => p.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new NotFoundException($"Payment #{paymentId} was not found.");

        if (role == UserRole.Customer && payment.Customer.UserId != userId)
        {
            throw new ForbiddenAccessException("You can only download receipts for your own payments.");
        }

        if (payment.Status != PaymentStatus.Succeeded || string.IsNullOrWhiteSpace(payment.ReceiptNumber))
        {
            throw new BusinessValidationException("Receipt is only available for succeeded payments.");
        }

        return new PaymentReceiptDto
        {
            ReceiptNumber = payment.ReceiptNumber,
            PaymentReference = payment.PaymentReference,
            GatewayTransactionId = payment.GatewayTransactionId ?? string.Empty,
            ApplicationNumber = payment.SolarQuote.SolarRequest.ApplicationNumber,
            QuoteNumber = payment.SolarQuote.QuoteNumber,
            CustomerName = payment.Customer.User.FullName,
            CustomerEmail = payment.Customer.User.Email,
            Location = $"{payment.SolarQuote.SolarRequest.Location}, {payment.SolarQuote.SolarRequest.City}",
            CapacityKw = payment.SolarQuote.SolarRequest.CapacityKw,
            GrossTotal = payment.SolarQuote.GrossTotal,
            GovernmentSubsidyAmount = payment.SolarQuote.GovernmentSubsidyAmount,
            GreenRebateAmount = payment.SolarQuote.GreenRebateAmount,
            PaidAmount = payment.Amount,
            Currency = payment.Currency,
            PaymentMethod = payment.PaymentMethod,
            PaidAtUtc = payment.PaidAt ?? payment.CreatedAt
        };
    }

    internal static PaymentDto MapToDto(Payment p) => new()
    {
        Id = p.Id,
        PaymentReference = p.PaymentReference,
        SolarQuoteId = p.SolarQuoteId,
        QuoteNumber = p.SolarQuote?.QuoteNumber ?? string.Empty,
        ApplicationNumber = p.SolarQuote?.SolarRequest?.ApplicationNumber ?? string.Empty,
        CustomerId = p.CustomerId,
        CustomerName = p.Customer?.User?.FullName ?? string.Empty,
        Amount = p.Amount,
        Currency = p.Currency,
        PaymentMethod = p.PaymentMethod,
        Status = p.Status,
        GatewayTransactionId = p.GatewayTransactionId,
        ReceiptNumber = p.ReceiptNumber,
        FailureReason = p.FailureReason,
        PaidAt = p.PaidAt,
        CreatedAt = p.CreatedAt
    };
}

public class InstallationService : IInstallationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IQrCodeService _qrCodeService;
    private readonly IPostApprovalPipeline _pipeline;
    private readonly IEmailService _emailService;

    public InstallationService(
        IUnitOfWork unitOfWork,
        IQrCodeService qrCodeService,
        IPostApprovalPipeline pipeline,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _qrCodeService = qrCodeService;
        _pipeline = pipeline;
        _emailService = emailService;
    }

    public async Task<InstallationDto> ScheduleInstallationAsync(ScheduleInstallationDto dto, int actorUserId, CancellationToken cancellationToken = default)
    {
        var request = await _unitOfWork.SolarRequests.Query()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .Include(s => s.Quotes).ThenInclude(q => q.Payments)
            .FirstOrDefaultAsync(s => s.Id == dto.SolarRequestId, cancellationToken)
            ?? throw new NotFoundException($"Solar application #{dto.SolarRequestId} was not found.");

        var paidPayment = request.Quotes
            .SelectMany(q => q.Payments)
            .FirstOrDefault(p => p.Status == PaymentStatus.Succeeded);

        if (paidPayment is null)
        {
            throw new BusinessValidationException("Installation can only be scheduled after payment verification.");
        }

        var existing = await _unitOfWork.Installations.Query()
            .AnyAsync(i => i.SolarRequestId == request.Id, cancellationToken);
        if (existing)
        {
            throw new ConflictException($"Installation is already scheduled for application {request.ApplicationNumber}.");
        }

        var engineerId = dto.EngineerId ?? request.AssignedEngineerId;
        if (engineerId.HasValue)
        {
            var engExists = await _unitOfWork.Engineers.Query().AnyAsync(e => e.Id == engineerId.Value, cancellationToken);
            if (!engExists)
            {
                throw new NotFoundException($"Engineer #{engineerId.Value} does not exist.");
            }
        }

        if (dto.EstimatedCompletionDate.Date < dto.ScheduledStartDate.Date)
        {
            throw new BusinessValidationException("Estimated completion date must be on or after scheduled start date.");
        }

        var qrToken = $"GREENGRID-VERIFY-{request.ApplicationNumber}-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";

        var installation = new Installation
        {
            SolarRequestId = request.Id,
            EngineerId = engineerId,
            PaymentId = paidPayment.Id,
            ScheduledStartDate = dto.ScheduledStartDate.Date,
            EstimatedCompletionDate = dto.EstimatedCompletionDate.Date,
            Status = InstallationStatus.Scheduled,
            ProgressPercentage = 10,
            MilestoneNotes = dto.MilestoneNotes ?? "Installation crew scheduled and equipment staged.",
            QrVerificationCode = qrToken,
            MaintenanceReminderDate = dto.EstimatedCompletionDate.Date.AddMonths(6)
        };

        await _unitOfWork.Installations.AddAsync(installation, cancellationToken);

        var oldStatus = request.Status;
        if (ApplicationWorkflowRules.CanTransition(oldStatus, ApplicationStatus.InstallationScheduled))
        {
            request.Status = ApplicationStatus.InstallationScheduled;
            _unitOfWork.SolarRequests.Update(request);
            _pipeline.LogStatusTransition(request.ApplicationNumber, oldStatus, ApplicationStatus.InstallationScheduled);
        }

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = request.Customer.UserId,
            Title = $"Installation Scheduled ({request.ApplicationNumber})",
            Message = $"Installation starts {installation.ScheduledStartDate:MMM dd, yyyy}. Verification QR: {qrToken}.",
            Type = NotificationType.Info,
            RelatedEntityType = nameof(Installation)
        }, cancellationToken);

        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = actorUserId,
            Action = "ScheduleInstallation",
            EntityName = nameof(Installation),
            EntityId = request.ApplicationNumber,
            Details = $"Scheduled installation starting {installation.ScheduledStartDate:yyyy-MM-dd}."
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetInstallationByIdAsync(installation.Id, actorUserId, UserRole.Admin, cancellationToken);
    }

    public async Task<IReadOnlyList<InstallationDto>> GetInstallationsAsync(int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var query = _unitOfWork.Installations.Query()
            .AsNoTracking()
            .Include(i => i.Engineer).ThenInclude(e => e!.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .AsQueryable();

        if (role == UserRole.Customer)
        {
            query = query.Where(i => i.SolarRequest.Customer.UserId == userId);
        }
        else if (role == UserRole.Engineer)
        {
            query = query.Where(i => i.Engineer != null && i.Engineer.UserId == userId);
        }

        var items = await query.OrderByDescending(i => i.ScheduledStartDate).ToListAsync(cancellationToken);
        return items.Select(i => MapToDto(i, _qrCodeService)).ToList();
    }

    public async Task<InstallationDto> GetInstallationByIdAsync(int id, int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var installation = await _unitOfWork.Installations.Query()
            .AsNoTracking()
            .Include(i => i.Engineer).ThenInclude(e => e!.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Installation #{id} was not found.");

        EnforceAccess(installation, userId, role);
        return MapToDto(installation, _qrCodeService);
    }

    public async Task<InstallationDto> UpdateProgressAsync(int id, UpdateInstallationProgressDto dto, int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var installation = await _unitOfWork.Installations.Query()
            .Include(i => i.Engineer).ThenInclude(e => e!.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Installation #{id} was not found.");

        EnforceAccess(installation, userId, role);

        installation.Status = dto.Status;
        installation.ProgressPercentage = dto.Status == InstallationStatus.Completed ? 100 : dto.ProgressPercentage;
        if (!string.IsNullOrWhiteSpace(dto.MilestoneNotes))
        {
            installation.MilestoneNotes = dto.MilestoneNotes.Trim();
        }

        var oldAppStatus = installation.SolarRequest.Status;
        if (dto.Status == InstallationStatus.Completed || installation.ProgressPercentage >= 100)
        {
            installation.Status = InstallationStatus.Completed;
            installation.ProgressPercentage = 100;
            installation.ActualCompletionDate = DateTime.UtcNow;
            installation.MaintenanceReminderDate = DateTime.UtcNow.AddMonths(6);

            if (ApplicationWorkflowRules.CanTransition(oldAppStatus, ApplicationStatus.Completed))
            {
                installation.SolarRequest.Status = ApplicationStatus.Completed;
                _unitOfWork.SolarRequests.Update(installation.SolarRequest);
                _pipeline.LogStatusTransition(installation.SolarRequest.ApplicationNumber, oldAppStatus, ApplicationStatus.Completed);
            }

            await _unitOfWork.Notifications.AddAsync(new Notification
            {
                UserId = installation.SolarRequest.Customer.UserId,
                Title = $"Installation Completed ({installation.SolarRequest.ApplicationNumber})",
                Message = $"Your {installation.SolarRequest.CapacityKw} kW solar installation is complete! QR Verification: {installation.QrVerificationCode}.",
                Type = NotificationType.Success,
                RelatedEntityType = nameof(Installation),
                RelatedEntityId = installation.Id
            }, cancellationToken);

            _emailService.QueueEmail(
                installation.SolarRequest.Customer.User.Email,
                $"GreenGrid Solar — Installation Completed ({installation.SolarRequest.ApplicationNumber})",
                $"<h2>Installation Complete!</h2><p>Your {installation.SolarRequest.CapacityKw} kW rooftop solar system is active.</p><p>QR Verification Code: <strong>{installation.QrVerificationCode}</strong></p>");
        }
        else if (ApplicationWorkflowRules.CanTransition(oldAppStatus, ApplicationStatus.InstallationInProgress))
        {
            installation.SolarRequest.Status = ApplicationStatus.InstallationInProgress;
            _unitOfWork.SolarRequests.Update(installation.SolarRequest);
            _pipeline.LogStatusTransition(installation.SolarRequest.ApplicationNumber, oldAppStatus, ApplicationStatus.InstallationInProgress);
        }

        _unitOfWork.Installations.Update(installation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(installation, _qrCodeService);
    }

    public async Task<InstallationDto?> VerifyByQrCodeAsync(string qrCode, CancellationToken cancellationToken = default)
    {
        var installation = await _unitOfWork.Installations.Query()
            .AsNoTracking()
            .Include(i => i.Engineer).ThenInclude(e => e!.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(i => i.QrVerificationCode == qrCode, cancellationToken);

        return installation is null ? null : MapToDto(installation, _qrCodeService);
    }

    private static void EnforceAccess(Installation installation, int userId, UserRole role)
    {
        if (role == UserRole.Customer && installation.SolarRequest.Customer.UserId != userId)
        {
            throw new ForbiddenAccessException("You can only view your own installation.");
        }

        if (role == UserRole.Engineer && installation.Engineer?.UserId != userId)
        {
            throw new ForbiddenAccessException("Engineers can only update installations assigned to them.");
        }
    }

    internal static InstallationDto MapToDto(Installation i, IQrCodeService qrService) => new()
    {
        Id = i.Id,
        SolarRequestId = i.SolarRequestId,
        ApplicationNumber = i.SolarRequest?.ApplicationNumber ?? string.Empty,
        CustomerName = i.SolarRequest?.Customer?.User?.FullName ?? string.Empty,
        Location = i.SolarRequest is null ? string.Empty : $"{i.SolarRequest.Location}, {i.SolarRequest.City}",
        CapacityKw = i.SolarRequest?.CapacityKw ?? 0m,
        EngineerId = i.EngineerId,
        EngineerName = i.Engineer?.User?.FullName,
        PaymentId = i.PaymentId,
        ScheduledStartDate = i.ScheduledStartDate,
        EstimatedCompletionDate = i.EstimatedCompletionDate,
        ActualCompletionDate = i.ActualCompletionDate,
        Status = i.Status,
        ProgressPercentage = i.ProgressPercentage,
        MilestoneNotes = i.MilestoneNotes,
        QrVerificationCode = i.QrVerificationCode,
        QrCodeSvg = qrService.GenerateSvg(i.QrVerificationCode),
        MaintenanceReminderDate = i.MaintenanceReminderDate,
        CreatedAt = i.CreatedAt
    };
}
