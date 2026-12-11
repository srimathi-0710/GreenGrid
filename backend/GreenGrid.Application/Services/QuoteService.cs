using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Domain.Interfaces;
using GreenGrid.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Application.Services;

public class QuoteService : IQuoteService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRebateCalculationService _rebateService;
    private readonly ISolarSavingsService _savingsService;
    private readonly IAiChatService _aiChatService;
    private readonly IPostApprovalPipeline _pipeline;
    private readonly IEmailService _emailService;

    public QuoteService(
        IUnitOfWork unitOfWork,
        IRebateCalculationService rebateService,
        ISolarSavingsService savingsService,
        IAiChatService aiChatService,
        IPostApprovalPipeline pipeline,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _rebateService = rebateService;
        _savingsService = savingsService;
        _aiChatService = aiChatService;
        _pipeline = pipeline;
        _emailService = emailService;
    }

    public async Task<SolarQuoteDto> GenerateQuoteAsync(CreateSolarQuoteDto dto, int actorUserId, CancellationToken cancellationToken = default)
    {
        if (dto.BaseInstallationCost <= 0)
        {
            throw new BusinessValidationException("Base installation cost must be greater than zero.");
        }

        var request = await _unitOfWork.SolarRequests.Query()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(s => s.Id == dto.SolarRequestId, cancellationToken)
            ?? throw new NotFoundException($"Solar application #{dto.SolarRequestId} was not found.");

        if (dto.InspectionId.HasValue)
        {
            var inspectionExists = await _unitOfWork.Inspections.Query()
                .AnyAsync(i => i.Id == dto.InspectionId.Value && i.SolarRequestId == request.Id, cancellationToken);
            if (!inspectionExists)
            {
                throw new BusinessValidationException("Referenced inspection does not belong to this solar application.");
            }
        }

        var grossTotal = dto.BaseInstallationCost + dto.EquipmentCost + dto.LaborCost;
        if (grossTotal <= 0)
        {
            throw new BusinessValidationException("Gross quote total must be greater than zero.");
        }

        var (rebateResult, ruleId) = await _rebateService.EvaluateRebateAsync(
            request.CapacityKw,
            request.RoofDirection,
            grossTotal,
            cancellationToken);

        var finalPayable = Math.Max(0m, grossTotal - dto.GovernmentSubsidyAmount - rebateResult.RebateAmount);

        var savings = _savingsService.PredictSavings(new SolarSavingsPredictionRequest
        {
            CapacityKw = request.CapacityKw,
            MonthlyConsumptionKwh = request.MonthlyConsumptionKwh > 0 ? request.MonthlyConsumptionKwh : request.CapacityKw * 120m,
            RoofDirection = request.RoofDirection,
            TariffPerKwh = 0.16m
        });

        var paybackYears = savings.EstimatedAnnualSavings > 0
            ? Math.Round(finalPayable / savings.EstimatedAnnualSavings, 2)
            : 0m;

        var count = await _unitOfWork.SolarQuotes.Query().CountAsync(cancellationToken);
        var quoteNumber = $"Q-{DateTime.UtcNow:yyyy}-{(count + 1):D4}";

        var quote = new SolarQuote
        {
            QuoteNumber = quoteNumber,
            SolarRequestId = request.Id,
            InspectionId = dto.InspectionId,
            RebateRuleId = ruleId,
            BaseInstallationCost = dto.BaseInstallationCost,
            EquipmentCost = dto.EquipmentCost,
            LaborCost = dto.LaborCost,
            GrossTotal = grossTotal,
            GovernmentSubsidyAmount = dto.GovernmentSubsidyAmount,
            GreenRebatePercentage = rebateResult.RebatePercentage,
            GreenRebateAmount = rebateResult.RebateAmount,
            FinalPayableAmount = finalPayable,
            EstimatedAnnualSavings = savings.EstimatedAnnualSavings,
            PaybackPeriodYears = paybackYears,
            Status = QuoteStatus.PendingCustomerApproval,
            ValidUntil = DateTime.UtcNow.AddDays(Math.Clamp(dto.ValidDays, 7, 90))
        };

        var tempDto = MapToDto(quote, request);
        quote.AiExplanation = await _aiChatService.ExplainQuoteAsync(tempDto, cancellationToken);

        await _unitOfWork.SolarQuotes.AddAsync(quote, cancellationToken);

        var oldStatus = request.Status;
        if (ApplicationWorkflowRules.CanTransition(oldStatus, ApplicationStatus.QuotationGenerated))
        {
            request.Status = ApplicationStatus.QuotationGenerated;
            _unitOfWork.SolarRequests.Update(request);
            _pipeline.LogStatusTransition(request.ApplicationNumber, oldStatus, ApplicationStatus.QuotationGenerated);
        }

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = request.Customer.UserId,
            Title = $"Solar Quotation Ready ({quoteNumber})",
            Message = $"Gross: ${grossTotal:N2} | Green Rebate ({quote.GreenRebatePercentage}%): -${quote.GreenRebateAmount:N2} | Final Payable: ${finalPayable:N2}.",
            Type = NotificationType.Info,
            RelatedEntityType = nameof(SolarQuote)
        }, cancellationToken);

        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = actorUserId,
            Action = "GenerateSolarQuote",
            EntityName = nameof(SolarQuote),
            EntityId = quoteNumber,
            Details = $"Generated quote {quoteNumber} for {request.ApplicationNumber}. Final payable: ${finalPayable:N2}."
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _emailService.QueueEmail(
            request.Customer.User.Email,
            $"GreenGrid Solar — Quotation {quoteNumber} Ready",
            $"<p>Hello {request.Customer.User.FullName},</p><p>Your solar quotation <strong>{quoteNumber}</strong> is ready.</p><p><strong>Final Payable:</strong> ${finalPayable:N2} (includes ${quote.GreenRebateAmount:N2} Green Rebate).</p>");

        return MapToDto(quote, request);
    }

    public async Task<IReadOnlyList<SolarQuoteDto>> GetQuotesAsync(int userId, UserRole role, int? solarRequestId = null, CancellationToken cancellationToken = default)
    {
        var query = _unitOfWork.SolarQuotes.Query()
            .AsNoTracking()
            .Include(q => q.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .AsQueryable();

        if (role == UserRole.Customer)
        {
            query = query.Where(q => q.SolarRequest.Customer.UserId == userId);
        }

        if (solarRequestId.HasValue)
        {
            query = query.Where(q => q.SolarRequestId == solarRequestId.Value);
        }

        var items = await query.OrderByDescending(q => q.CreatedAt).ToListAsync(cancellationToken);
        return items.Select(q => MapToDto(q, q.SolarRequest)).ToList();
    }

    public async Task<SolarQuoteDto> GetQuoteByIdAsync(int id, int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var quote = await _unitOfWork.SolarQuotes.Query()
            .AsNoTracking()
            .Include(q => q.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Quotation #{id} was not found.");

        if (role == UserRole.Customer && quote.SolarRequest.Customer.UserId != userId)
        {
            throw new ForbiddenAccessException("You can only view your own solar quotations.");
        }

        return MapToDto(quote, quote.SolarRequest);
    }

    public async Task<SolarQuoteDto> CustomerRespondToQuoteAsync(int id, bool accept, int customerUserId, CancellationToken cancellationToken = default)
    {
        var quote = await _unitOfWork.SolarQuotes.Query()
            .Include(q => q.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Quotation #{id} was not found.");

        if (quote.SolarRequest.Customer.UserId != customerUserId)
        {
            throw new ForbiddenAccessException("You can only approve or reject your own quotations.");
        }

        if (quote.Status != QuoteStatus.PendingCustomerApproval)
        {
            throw new BusinessValidationException($"Quotation is already in '{quote.Status}' status.");
        }

        if (quote.ValidUntil < DateTime.UtcNow)
        {
            quote.Status = QuoteStatus.Expired;
            _unitOfWork.SolarQuotes.Update(quote);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw new BusinessValidationException("This quotation has expired.");
        }

        quote.Status = accept ? QuoteStatus.Approved : QuoteStatus.Rejected;
        quote.CustomerApprovedAt = accept ? DateTime.UtcNow : null;
        _unitOfWork.SolarQuotes.Update(quote);

        var oldStatus = quote.SolarRequest.Status;
        var nextStatus = accept ? ApplicationStatus.QuotationAccepted : ApplicationStatus.Rejected;
        if (ApplicationWorkflowRules.CanTransition(oldStatus, nextStatus))
        {
            quote.SolarRequest.Status = nextStatus;
            _unitOfWork.SolarRequests.Update(quote.SolarRequest);
            _pipeline.LogStatusTransition(quote.SolarRequest.ApplicationNumber, oldStatus, nextStatus);
        }

        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = customerUserId,
            UserEmail = quote.SolarRequest.Customer.User.Email,
            Action = accept ? "CustomerApprovedQuote" : "CustomerRejectedQuote",
            EntityName = nameof(SolarQuote),
            EntityId = quote.QuoteNumber,
            Details = $"Customer {(accept ? "approved" : "rejected")} quote {quote.QuoteNumber}."
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(quote, quote.SolarRequest);
    }

    internal static SolarQuoteDto MapToDto(SolarQuote q, SolarRequest sr) => new()
    {
        Id = q.Id,
        QuoteNumber = q.QuoteNumber,
        SolarRequestId = q.SolarRequestId,
        ApplicationNumber = sr.ApplicationNumber,
        CustomerName = sr.Customer?.User?.FullName ?? string.Empty,
        CapacityKw = sr.CapacityKw,
        RoofDirection = sr.RoofDirection,
        InspectionId = q.InspectionId,
        RebateRuleId = q.RebateRuleId,
        BaseInstallationCost = q.BaseInstallationCost,
        EquipmentCost = q.EquipmentCost,
        LaborCost = q.LaborCost,
        GrossTotal = q.GrossTotal,
        GovernmentSubsidyAmount = q.GovernmentSubsidyAmount,
        GreenRebatePercentage = q.GreenRebatePercentage,
        GreenRebateAmount = q.GreenRebateAmount,
        FinalPayableAmount = q.FinalPayableAmount,
        EstimatedAnnualSavings = q.EstimatedAnnualSavings,
        PaybackPeriodYears = q.PaybackPeriodYears,
        AiExplanation = q.AiExplanation,
        Status = q.Status,
        ValidUntil = q.ValidUntil,
        CustomerApprovedAt = q.CustomerApprovedAt,
        CreatedAt = q.CreatedAt
    };
}
