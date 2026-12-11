using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Domain.Interfaces;
using GreenGrid.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Application.Services;

public class InspectionService : IInspectionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPostApprovalPipeline _pipeline;
    private readonly IEmailService _emailService;

    public InspectionService(
        IUnitOfWork unitOfWork,
        IPostApprovalPipeline pipeline,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _pipeline = pipeline;
        _emailService = emailService;
    }

    public async Task<InspectionDto> ScheduleInspectionAsync(ScheduleInspectionDto dto, int actorUserId, CancellationToken cancellationToken = default)
    {
        var solarRequest = await _unitOfWork.SolarRequests.Query()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(s => s.Id == dto.SolarRequestId, cancellationToken)
            ?? throw new NotFoundException($"Solar application #{dto.SolarRequestId} was not found.");

        var engineer = await _unitOfWork.Engineers.Query()
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == dto.EngineerId, cancellationToken)
            ?? throw new NotFoundException($"Engineer #{dto.EngineerId} does not exist.");

        if (!engineer.IsAvailable || !engineer.User.IsActive)
        {
            throw new BusinessValidationException($"Engineer {engineer.User.FullName} is not available for scheduling.");
        }

        // Prevent conflicting schedules for the same engineer on the same date & slot
        var scheduledDay = dto.ScheduledDate.Date;
        var hasConflict = await _unitOfWork.Inspections.Query()
            .AnyAsync(i =>
                i.EngineerId == dto.EngineerId &&
                i.ScheduledDate.Date == scheduledDay &&
                i.ScheduledTimeSlot == dto.ScheduledTimeSlot &&
                i.Status != InspectionStatus.Cancelled,
                cancellationToken);

        if (hasConflict)
        {
            throw new ConflictException(
                $"Engineer {engineer.User.FullName} already has an inspection scheduled on {scheduledDay:yyyy-MM-dd} during {dto.ScheduledTimeSlot}.");
        }

        if (!ApplicationWorkflowRules.CanTransition(solarRequest.Status, ApplicationStatus.InspectionScheduled))
        {
            // Allow scheduling when Submitted/UnderReview by moving through EngineerAllocated logically if staff schedules directly
            if (solarRequest.Status is not (ApplicationStatus.Submitted or ApplicationStatus.UnderReview or ApplicationStatus.EngineerAllocated or ApplicationStatus.InspectionScheduled))
            {
                throw new BusinessValidationException($"Cannot schedule inspection when application is in '{solarRequest.Status}' status.");
            }
        }

        var inspection = new Inspection
        {
            SolarRequestId = solarRequest.Id,
            EngineerId = engineer.Id,
            ScheduledDate = scheduledDay,
            ScheduledTimeSlot = dto.ScheduledTimeSlot.Trim(),
            Status = InspectionStatus.Scheduled,
            RoofSuitability = "Pending"
        };

        await _unitOfWork.Inspections.AddAsync(inspection, cancellationToken);

        var oldStatus = solarRequest.Status;
        solarRequest.AssignedEngineerId = engineer.Id;
        solarRequest.Status = ApplicationStatus.InspectionScheduled;
        _unitOfWork.SolarRequests.Update(solarRequest);

        _pipeline.LogStatusTransition(solarRequest.ApplicationNumber, oldStatus, ApplicationStatus.InspectionScheduled);

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = solarRequest.Customer.UserId,
            Title = $"Inspection Scheduled ({solarRequest.ApplicationNumber})",
            Message = $"Site inspection scheduled for {scheduledDay:MMM dd, yyyy} ({inspection.ScheduledTimeSlot}) with Engineer {engineer.User.FullName}.",
            Type = NotificationType.Info,
            RelatedEntityType = nameof(Inspection)
        }, cancellationToken);

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = engineer.UserId,
            Title = $"Inspection Scheduled: {solarRequest.ApplicationNumber}",
            Message = $"Inspect {solarRequest.Location}, {solarRequest.City} on {scheduledDay:MMM dd, yyyy} ({inspection.ScheduledTimeSlot}).",
            Type = NotificationType.Info,
            RelatedEntityType = nameof(Inspection)
        }, cancellationToken);

        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = actorUserId,
            Action = "ScheduleInspection",
            EntityName = nameof(Inspection),
            EntityId = solarRequest.ApplicationNumber,
            Details = $"Scheduled inspection for {solarRequest.ApplicationNumber} with {engineer.EmployeeCode} on {scheduledDay:yyyy-MM-dd} {inspection.ScheduledTimeSlot}."
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _emailService.QueueEmail(
            solarRequest.Customer.User.Email,
            $"GreenGrid Solar — Inspection Scheduled ({solarRequest.ApplicationNumber})",
            $"<p>Your rooftop inspection for application <strong>{solarRequest.ApplicationNumber}</strong> is scheduled for <strong>{scheduledDay:yyyy-MM-dd}</strong> ({inspection.ScheduledTimeSlot}) with Engineer {engineer.User.FullName}.</p>");

        return await GetInspectionByIdAsync(inspection.Id, actorUserId, UserRole.Admin, cancellationToken);
    }

    public async Task<PagedResult<InspectionDto>> GetInspectionsAsync(int userId, UserRole role, PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var dbQuery = _unitOfWork.Inspections.Query()
            .AsNoTracking()
            .Include(i => i.Engineer).ThenInclude(e => e.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .AsQueryable();

        if (role == UserRole.Engineer)
        {
            dbQuery = dbQuery.Where(i => i.Engineer.UserId == userId);
        }
        else if (role == UserRole.Customer)
        {
            dbQuery = dbQuery.Where(i => i.SolarRequest.Customer.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            dbQuery = dbQuery.Where(i =>
                i.SolarRequest.ApplicationNumber.Contains(term) ||
                i.SolarRequest.City.Contains(term) ||
                i.Engineer.User.FullName.Contains(term) ||
                i.SolarRequest.Customer.User.FullName.Contains(term));
        }

        dbQuery = dbQuery.OrderByDescending(i => i.ScheduledDate);
        var totalCount = await dbQuery.CountAsync(cancellationToken);
        var items = await dbQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<InspectionDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    public async Task<InspectionDto> GetInspectionByIdAsync(int id, int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var inspection = await _unitOfWork.Inspections.Query()
            .AsNoTracking()
            .Include(i => i.Engineer).ThenInclude(e => e.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Inspection #{id} was not found.");

        EnforceAccess(inspection, userId, role);
        return MapToDto(inspection);
    }

    public async Task<InspectionDto> UpdateStatusAsync(int id, UpdateInspectionStatusDto dto, int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var inspection = await _unitOfWork.Inspections.Query()
            .Include(i => i.Engineer).ThenInclude(e => e.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Inspection #{id} was not found.");

        EnforceAccess(inspection, userId, role);

        inspection.Status = dto.Status;
        if (!string.IsNullOrWhiteSpace(dto.Notes))
        {
            inspection.StructuralNotes = dto.Notes.Trim();
        }

        _unitOfWork.Inspections.Update(inspection);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(inspection);
    }

    public async Task<InspectionDto> SubmitReportAsync(int id, SubmitInspectionReportDto dto, int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var inspection = await _unitOfWork.Inspections.Query()
            .Include(i => i.Engineer).ThenInclude(e => e.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Inspection #{id} was not found.");

        EnforceAccess(inspection, userId, role);

        inspection.RoofSuitability = dto.RoofSuitability.Trim();
        inspection.ShadingFactorPercent = dto.ShadingFactorPercent;
        inspection.RecommendedPanelType = dto.RecommendedPanelType.Trim();
        inspection.RecommendedCapacityKw = dto.RecommendedCapacityKw;
        inspection.StructuralNotes = dto.StructuralNotes?.Trim();
        inspection.Findings = dto.Findings.Trim();
        if (dto.PhotoUrls.Count > 0)
        {
            var existing = string.IsNullOrWhiteSpace(inspection.PhotoUrls)
                ? new List<string>()
                : inspection.PhotoUrls.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList();
            existing.AddRange(dto.PhotoUrls);
            inspection.PhotoUrls = string.Join(';', existing.Distinct());
        }

        inspection.Status = InspectionStatus.Completed;
        inspection.CompletedAt = DateTime.UtcNow;
        _unitOfWork.Inspections.Update(inspection);

        var oldStatus = inspection.SolarRequest.Status;
        if (ApplicationWorkflowRules.CanTransition(oldStatus, ApplicationStatus.InspectionCompleted))
        {
            inspection.SolarRequest.Status = ApplicationStatus.InspectionCompleted;
            _unitOfWork.SolarRequests.Update(inspection.SolarRequest);
            _pipeline.LogStatusTransition(inspection.SolarRequest.ApplicationNumber, oldStatus, ApplicationStatus.InspectionCompleted);
        }

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = inspection.SolarRequest.Customer.UserId,
            Title = $"Inspection Report Ready ({inspection.SolarRequest.ApplicationNumber})",
            Message = $"Roof suitability: {inspection.RoofSuitability}. Recommended panel: {inspection.RecommendedPanelType} ({inspection.RecommendedCapacityKw} kW).",
            Type = NotificationType.Success,
            RelatedEntityType = nameof(Inspection),
            RelatedEntityId = inspection.Id
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(inspection);
    }

    public async Task<InspectionDto> AttachPhotoAsync(int id, string photoUrl, int userId, UserRole role, CancellationToken cancellationToken = default)
    {
        var inspection = await _unitOfWork.Inspections.Query()
            .Include(i => i.Engineer).ThenInclude(e => e.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Inspection #{id} was not found.");

        EnforceAccess(inspection, userId, role);

        var existing = string.IsNullOrWhiteSpace(inspection.PhotoUrls)
            ? new List<string>()
            : inspection.PhotoUrls.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList();
        existing.Add(photoUrl);
        inspection.PhotoUrls = string.Join(';', existing.Distinct());
        _unitOfWork.Inspections.Update(inspection);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(inspection);
    }

    private static void EnforceAccess(Inspection inspection, int userId, UserRole role)
    {
        if (role == UserRole.Customer && inspection.SolarRequest.Customer.UserId != userId)
        {
            throw new ForbiddenAccessException("You can only view inspections for your own applications.");
        }

        if (role == UserRole.Engineer && inspection.Engineer.UserId != userId)
        {
            throw new ForbiddenAccessException("Engineers can only access their own assigned inspections.");
        }
    }

    internal static InspectionDto MapToDto(Inspection i) => new()
    {
        Id = i.Id,
        SolarRequestId = i.SolarRequestId,
        ApplicationNumber = i.SolarRequest?.ApplicationNumber ?? string.Empty,
        EngineerId = i.EngineerId,
        EngineerName = i.Engineer?.User?.FullName ?? string.Empty,
        CustomerName = i.SolarRequest?.Customer?.User?.FullName ?? string.Empty,
        Location = i.SolarRequest?.Location ?? string.Empty,
        City = i.SolarRequest?.City ?? string.Empty,
        RequestedCapacityKw = i.SolarRequest?.CapacityKw ?? 0m,
        RoofAreaSqFt = i.SolarRequest?.RoofAreaSqFt ?? 0m,
        RoofDirection = i.SolarRequest?.RoofDirection ?? RoofDirection.South,
        ScheduledDate = i.ScheduledDate,
        ScheduledTimeSlot = i.ScheduledTimeSlot,
        Status = i.Status,
        RoofSuitability = i.RoofSuitability,
        ShadingFactorPercent = i.ShadingFactorPercent,
        RecommendedPanelType = i.RecommendedPanelType,
        RecommendedCapacityKw = i.RecommendedCapacityKw,
        StructuralNotes = i.StructuralNotes,
        Findings = i.Findings,
        PhotoUrls = string.IsNullOrWhiteSpace(i.PhotoUrls)
            ? Array.Empty<string>()
            : i.PhotoUrls.Split(';', StringSplitOptions.RemoveEmptyEntries),
        CompletedAt = i.CompletedAt,
        CreatedAt = i.CreatedAt
    };
}
