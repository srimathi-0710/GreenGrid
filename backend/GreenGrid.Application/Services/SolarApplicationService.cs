using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Delegates;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Domain.Interfaces;
using GreenGrid.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Application.Services;

public class SolarApplicationService : ISolarApplicationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPostApprovalPipeline _postApprovalPipeline;
    private readonly IEmailService _emailService;

    public SolarApplicationService(
        IUnitOfWork unitOfWork,
        IPostApprovalPipeline postApprovalPipeline,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _postApprovalPipeline = postApprovalPipeline;
        _emailService = emailService;
    }

    public async Task<SolarRequestDto> CreateApplicationAsync(int userId, CreateSolarRequestDto request, CancellationToken cancellationToken = default)
    {
        var customer = await _unitOfWork.Customers.Query()
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Customer profile not found for current user.");

        if (request.CapacityKw < 1 || request.CapacityKw > 50)
        {
            throw new BusinessValidationException("Solar capacity must be between 1 and 50 kW.");
        }

        var count = await _unitOfWork.SolarRequests.Query().CountAsync(cancellationToken);
        var appNumber = $"GG-{DateTime.UtcNow:yyyy}-{(count + 1):D4}";

        var entity = new SolarRequest
        {
            ApplicationNumber = appNumber,
            CustomerId = customer.Id,
            RoofAreaSqFt = request.RoofAreaSqFt,
            CapacityKw = request.CapacityKw,
            Location = request.Location.Trim(),
            City = request.City.Trim(),
            RoofDirection = request.RoofDirection,
            RoofType = request.RoofType.Trim(),
            MonthlyElectricityBill = request.MonthlyElectricityBill,
            MonthlyConsumptionKwh = request.MonthlyConsumptionKwh,
            Notes = request.Notes?.Trim(),
            Status = request.SubmitImmediately ? ApplicationStatus.Submitted : ApplicationStatus.Draft,
            SubmittedAt = DateTime.UtcNow
        };

        await _unitOfWork.SolarRequests.AddAsync(entity, cancellationToken);
        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = userId,
            UserEmail = customer.User.Email,
            Action = "CreateSolarApplication",
            EntityName = nameof(SolarRequest),
            EntityId = appNumber,
            Details = $"Submitted {entity.CapacityKw} kW request at {entity.City} ({entity.RoofDirection})."
        }, cancellationToken);

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = userId,
            Title = $"Application {appNumber} Created",
            Message = $"Your {entity.CapacityKw} kW rooftop solar application has been {(request.SubmitImmediately ? "submitted" : "saved as draft")}.",
            Type = NotificationType.Info,
            RelatedEntityType = nameof(SolarRequest)
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _emailService.QueueEmail(
            customer.User.Email,
            $"GreenGrid Solar — Application {appNumber} Received",
            $"<p>Hello {customer.User.FullName},</p><p>We received your rooftop solar application <strong>{appNumber}</strong> for {entity.CapacityKw} kW in {entity.City}.</p>");

        return await GetApplicationByIdAsync(entity.Id, userId, UserRole.Customer, cancellationToken);
    }

    public async Task<SolarRequestDto> AttachDocumentAsync(int requestId, int userId, UserRole role, string documentPath, CancellationToken cancellationToken = default)
    {
        var entity = await _unitOfWork.SolarRequests.Query()
            .Include(s => s.Customer)
            .FirstOrDefaultAsync(s => s.Id == requestId, cancellationToken)
            ?? throw new NotFoundException($"Solar application #{requestId} was not found.");

        if (role == UserRole.Customer && entity.Customer.UserId != userId)
        {
            throw new ForbiddenAccessException("You can only upload documents to your own solar applications.");
        }

        var existing = string.IsNullOrWhiteSpace(entity.SupportingDocumentPaths)
            ? new List<string>()
            : entity.SupportingDocumentPaths.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList();

        existing.Add(documentPath);
        entity.SupportingDocumentPaths = string.Join(';', existing);
        _unitOfWork.SolarRequests.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetApplicationByIdAsync(entity.Id, userId, role, cancellationToken);
    }

    public async Task<PagedResult<SolarRequestDto>> GetApplicationsAsync(
        int userId,
        UserRole role,
        SolarRequestFilterQuery filter,
        CancellationToken cancellationToken = default)
    {
        var query = _unitOfWork.SolarRequests.Query()
            .AsNoTracking()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .Include(s => s.AssignedEngineer).ThenInclude(e => e!.User)
            .AsQueryable();

        // Ownership filtering
        if (role == UserRole.Customer)
        {
            query = query.Where(s => s.Customer.UserId == userId);
        }
        else if (role == UserRole.Engineer)
        {
            query = query.Where(s => s.AssignedEngineer != null && s.AssignedEngineer.UserId == userId);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(s => s.Status == filter.Status.Value);
        }

        if (filter.MinCapacityKw.HasValue)
        {
            query = query.Where(s => s.CapacityKw >= filter.MinCapacityKw.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.City))
        {
            var city = filter.City.Trim();
            query = query.Where(s => s.City.Contains(city));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(s =>
                s.ApplicationNumber.Contains(term) ||
                s.Location.Contains(term) ||
                s.City.Contains(term) ||
                s.Customer.User.FullName.Contains(term));
        }

        query = (filter.SortBy?.ToLowerInvariant(), filter.SortDesc) switch
        {
            ("capacity", true) => query.OrderByDescending(s => s.CapacityKw),
            ("capacity", false) => query.OrderBy(s => s.CapacityKw),
            ("status", true) => query.OrderByDescending(s => s.Status),
            ("status", false) => query.OrderBy(s => s.Status),
            ("createdat", false) => query.OrderBy(s => s.CreatedAt),
            _ => query.OrderByDescending(s => s.CreatedAt)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<SolarRequestDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<SolarRequestDto> GetApplicationByIdAsync(int id, int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var entity = await _unitOfWork.SolarRequests.Query()
            .AsNoTracking()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .Include(s => s.AssignedEngineer).ThenInclude(e => e!.User)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Solar application #{id} was not found.");

        if (role == UserRole.Customer && entity.Customer.UserId != userId)
        {
            throw new ForbiddenAccessException("Access denied to another customer's solar application.");
        }

        if (role == UserRole.Engineer && entity.AssignedEngineer?.UserId != userId)
        {
            throw new ForbiddenAccessException("Engineers can only access solar applications assigned to them.");
        }

        return MapToDto(entity);
    }

    public async Task<IReadOnlyList<SolarRequestDto>> GetHighCapacityRequestsAsync(decimal minCapacityKw = 5m, CancellationToken cancellationToken = default)
    {
        var items = await _unitOfWork.SolarRequests.Query()
            .AsNoTracking()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .Include(s => s.AssignedEngineer).ThenInclude(e => e!.User)
            .Where(s => s.CapacityKw >= minCapacityKw)
            .OrderByDescending(s => s.CapacityKw)
            .ThenByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);

        return items.Select(MapToDto).ToList();
    }

    public async Task<SolarRequestDto> AllocateEngineerAsync(AllocateEngineerDto dto, int actorUserId, CancellationToken cancellationToken = default)
    {
        var request = await _unitOfWork.SolarRequests.Query()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(s => s.Id == dto.SolarRequestId, cancellationToken)
            ?? throw new NotFoundException($"Solar application #{dto.SolarRequestId} was not found.");

        Engineer? selectedEngineer;
        if (dto.AutoAllocate || !dto.EngineerId.HasValue)
        {
            // Automatic allocation: available engineers, matching service location prioritized, lowest active workload
            var candidates = await _unitOfWork.Engineers.Query()
                .Include(e => e.User)
                .Include(e => e.Inspections)
                .Where(e => e.IsAvailable && e.User.IsActive)
                .ToListAsync(cancellationToken);

            selectedEngineer = candidates
                .Select(e => new
                {
                    Engineer = e,
                    ActiveCount = e.Inspections.Count(i => i.Status == InspectionStatus.Scheduled || i.Status == InspectionStatus.InProgress),
                    LocationMatch = e.ServiceLocation.Equals(request.City, StringComparison.OrdinalIgnoreCase)
                })
                .Where(x => x.ActiveCount < x.Engineer.MaxConcurrentInspections)
                .OrderByDescending(x => x.LocationMatch)
                .ThenBy(x => x.ActiveCount)
                .ThenByDescending(x => x.Engineer.YearsOfExperience)
                .Select(x => x.Engineer)
                .FirstOrDefault();

            if (selectedEngineer is null)
            {
                throw new BusinessValidationException("No available engineers with open capacity found for automatic allocation.");
            }
        }
        else
        {
            selectedEngineer = await _unitOfWork.Engineers.Query()
                .Include(e => e.User)
                .Include(e => e.Inspections)
                .FirstOrDefaultAsync(e => e.Id == dto.EngineerId.Value, cancellationToken)
                ?? throw new NotFoundException($"Engineer #{dto.EngineerId.Value} does not exist.");

            if (!selectedEngineer.IsAvailable || !selectedEngineer.User.IsActive)
            {
                throw new BusinessValidationException($"Engineer {selectedEngineer.User.FullName} is currently unavailable.");
            }

            var activeWorkload = selectedEngineer.Inspections.Count(i => i.Status == InspectionStatus.Scheduled || i.Status == InspectionStatus.InProgress);
            if (activeWorkload >= selectedEngineer.MaxConcurrentInspections)
            {
                throw new BusinessValidationException($"Engineer {selectedEngineer.User.FullName} has reached maximum concurrent inspection capacity ({selectedEngineer.MaxConcurrentInspections}).");
            }
        }

        if (!ApplicationWorkflowRules.CanTransition(request.Status, ApplicationStatus.EngineerAllocated))
        {
            throw new BusinessValidationException($"Cannot allocate engineer while application is in '{request.Status}' status.");
        }

        var oldStatus = request.Status;
        request.AssignedEngineerId = selectedEngineer.Id;
        request.Status = ApplicationStatus.EngineerAllocated;
        _unitOfWork.SolarRequests.Update(request);

        _postApprovalPipeline.LogStatusTransition(request.ApplicationNumber, oldStatus, request.Status);

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = request.Customer.UserId,
            Title = "Solar Engineer Assigned",
            Message = $"Engineer {selectedEngineer.User.FullName} ({selectedEngineer.EmployeeCode}) has been allocated to application {request.ApplicationNumber}.",
            Type = NotificationType.Info,
            RelatedEntityType = nameof(SolarRequest),
            RelatedEntityId = request.Id
        }, cancellationToken);

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = selectedEngineer.UserId,
            Title = $"New Application Assigned: {request.ApplicationNumber}",
            Message = $"You have been assigned to inspect {request.CapacityKw} kW rooftop solar site at {request.Location}, {request.City}.",
            Type = NotificationType.Info,
            RelatedEntityType = nameof(SolarRequest),
            RelatedEntityId = request.Id
        }, cancellationToken);

        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = actorUserId,
            Action = "AllocateEngineer",
            EntityName = nameof(SolarRequest),
            EntityId = request.Id.ToString(),
            Details = $"Allocated Engineer #{selectedEngineer.Id} ({selectedEngineer.EmployeeCode}) to {request.ApplicationNumber}."
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _emailService.QueueEmail(
            request.Customer.User.Email,
            $"GreenGrid Solar — Engineer Allocated ({request.ApplicationNumber})",
            $"<p>Engineer <strong>{selectedEngineer.User.FullName}</strong> has been assigned to your application <strong>{request.ApplicationNumber}</strong>.</p>");

        return await GetApplicationByIdAsync(request.Id, actorUserId, UserRole.Admin, cancellationToken);
    }

    public async Task<SolarRequestDto> TransitionStatusAsync(
        int id,
        UpdateApplicationStatusDto dto,
        int actorUserId,
        string actorEmail,
        CancellationToken cancellationToken = default)
    {
        var request = await _unitOfWork.SolarRequests.Query()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Solar application #{id} was not found.");

        if (!ApplicationWorkflowRules.CanTransition(request.Status, dto.NewStatus))
        {
            throw new BusinessValidationException($"Invalid status transition from '{request.Status}' to '{dto.NewStatus}'.");
        }

        var oldStatus = request.Status;
        request.Status = dto.NewStatus;
        if (!string.IsNullOrWhiteSpace(dto.ReasonOrNotes))
        {
            request.Notes = string.IsNullOrWhiteSpace(request.Notes)
                ? dto.ReasonOrNotes.Trim()
                : $"{request.Notes} | {dto.ReasonOrNotes.Trim()}";
        }

        _unitOfWork.SolarRequests.Update(request);
        _postApprovalPipeline.LogStatusTransition(request.ApplicationNumber, oldStatus, dto.NewStatus);

        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = actorUserId,
            UserEmail = actorEmail,
            Action = "TransitionApplicationStatus",
            EntityName = nameof(SolarRequest),
            EntityId = request.Id.ToString(),
            Details = $"Changed {request.ApplicationNumber} status from {oldStatus} to {dto.NewStatus}."
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetApplicationByIdAsync(request.Id, actorUserId, UserRole.Admin, cancellationToken);
    }

    public async Task<SolarRequestDto> ApproveApplicationAsync(int id, int actorUserId, string actorEmail, CancellationToken cancellationToken = default)
    {
        var request = await _unitOfWork.SolarRequests.Query()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Solar application #{id} was not found.");

        if (!ApplicationWorkflowRules.CanTransition(request.Status, ApplicationStatus.Approved))
        {
            throw new BusinessValidationException($"Application in '{request.Status}' status cannot be approved directly.");
        }

        var oldStatus = request.Status;
        request.Status = ApplicationStatus.Approved;
        request.ApprovedAt = DateTime.UtcNow;
        _unitOfWork.SolarRequests.Update(request);

        _postApprovalPipeline.LogStatusTransition(request.ApplicationNumber, oldStatus, ApplicationStatus.Approved);

        // Execute Multicast Delegate (logs approval + triggers notification/email + records audit log)
        _postApprovalPipeline.ExecutePostApprovalActions(new ApprovalEventContext(
            request.Id,
            request.ApplicationNumber,
            request.Customer.UserId,
            request.Customer.User.Email,
            request.Customer.User.FullName,
            actorUserId,
            actorEmail,
            request.CapacityKw,
            DateTime.UtcNow));

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetApplicationByIdAsync(request.Id, actorUserId, UserRole.Admin, cancellationToken);
    }

    public async Task<SolarRequestDto> RejectApplicationAsync(int id, RejectApplicationDto dto, int actorUserId, string actorEmail, CancellationToken cancellationToken = default)
    {
        var request = await _unitOfWork.SolarRequests.Query()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Solar application #{id} was not found.");

        if (!ApplicationWorkflowRules.CanTransition(request.Status, ApplicationStatus.Rejected))
        {
            throw new BusinessValidationException($"Application in '{request.Status}' status cannot be rejected.");
        }

        var oldStatus = request.Status;
        request.Status = ApplicationStatus.Rejected;
        request.RejectionReason = dto.Reason.Trim();
        _unitOfWork.SolarRequests.Update(request);

        _postApprovalPipeline.LogStatusTransition(request.ApplicationNumber, oldStatus, ApplicationStatus.Rejected);

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = request.Customer.UserId,
            Title = $"Application {request.ApplicationNumber} Rejected",
            Message = $"Reason: {request.RejectionReason}",
            Type = NotificationType.Warning,
            RelatedEntityType = nameof(SolarRequest),
            RelatedEntityId = request.Id
        }, cancellationToken);

        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = actorUserId,
            UserEmail = actorEmail,
            Action = "RejectSolarApplication",
            EntityName = nameof(SolarRequest),
            EntityId = request.Id.ToString(),
            Details = $"Rejected {request.ApplicationNumber}. Reason: {request.RejectionReason}"
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _emailService.QueueEmail(
            request.Customer.User.Email,
            $"GreenGrid Solar — Application {request.ApplicationNumber} Update",
            $"<p>Hello {request.Customer.User.FullName},</p><p>Unfortunately your application <strong>{request.ApplicationNumber}</strong> was not approved.</p><p><strong>Reason:</strong> {request.RejectionReason}</p>");

        return await GetApplicationByIdAsync(request.Id, actorUserId, UserRole.Admin, cancellationToken);
    }

    internal static SolarRequestDto MapToDto(SolarRequest entity)
    {
        var eligible = RebateCalculationService.DefaultEligibilityPredicate(entity.CapacityKw, entity.RoofDirection);
        return new SolarRequestDto
        {
            Id = entity.Id,
            ApplicationNumber = entity.ApplicationNumber,
            CustomerId = entity.CustomerId,
            CustomerName = entity.Customer?.User?.FullName ?? string.Empty,
            CustomerEmail = entity.Customer?.User?.Email ?? string.Empty,
            AssignedEngineerId = entity.AssignedEngineerId,
            AssignedEngineerName = entity.AssignedEngineer?.User?.FullName,
            AssignedEngineerCode = entity.AssignedEngineer?.EmployeeCode,
            RoofAreaSqFt = entity.RoofAreaSqFt,
            CapacityKw = entity.CapacityKw,
            Location = entity.Location,
            City = entity.City,
            RoofDirection = entity.RoofDirection,
            RoofType = entity.RoofType,
            MonthlyElectricityBill = entity.MonthlyElectricityBill,
            MonthlyConsumptionKwh = entity.MonthlyConsumptionKwh,
            Status = entity.Status,
            Notes = entity.Notes,
            SupportingDocuments = string.IsNullOrWhiteSpace(entity.SupportingDocumentPaths)
                ? Array.Empty<string>()
                : entity.SupportingDocumentPaths.Split(';', StringSplitOptions.RemoveEmptyEntries),
            RejectionReason = entity.RejectionReason,
            IsGreenRebateEligible = eligible,
            EstimatedGreenRebatePercentage = eligible ? 18m : 0m,
            SubmittedAt = entity.SubmittedAt,
            ApprovedAt = entity.ApprovedAt,
            CreatedAt = entity.CreatedAt
        };
    }
}
