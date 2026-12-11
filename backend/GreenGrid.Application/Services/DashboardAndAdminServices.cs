using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IQrCodeService _qrCodeService;

    public DashboardService(IUnitOfWork unitOfWork, IQrCodeService qrCodeService)
    {
        _unitOfWork = unitOfWork;
        _qrCodeService = qrCodeService;
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default)
    {
        var totalCustomers = await _unitOfWork.Customers.Query().CountAsync(cancellationToken);
        var totalEngineers = await _unitOfWork.Engineers.Query().CountAsync(cancellationToken);
        var requests = await _unitOfWork.SolarRequests.Query()
            .AsNoTracking()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .Include(s => s.AssignedEngineer).ThenInclude(e => e!.User)
            .ToListAsync(cancellationToken);

        var scheduledInspections = await _unitOfWork.Inspections.Query()
            .CountAsync(i => i.Status == InspectionStatus.Scheduled || i.Status == InspectionStatus.InProgress, cancellationToken);

        var installations = await _unitOfWork.Installations.Query().AsNoTracking().ToListAsync(cancellationToken);
        var succeededPayments = await _unitOfWork.Payments.Query()
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Succeeded)
            .ToListAsync(cancellationToken);

        var approvedQuotes = await _unitOfWork.SolarQuotes.Query()
            .AsNoTracking()
            .Where(q => q.Status == QuoteStatus.Approved || q.Status == QuoteStatus.Paid)
            .ToListAsync(cancellationToken);

        var byStatus = requests
            .GroupBy(r => r.Status)
            .Select(g => new StatusCountDto { Status = g.Key.ToString(), Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        var highCapacity = requests
            .Where(r => r.CapacityKw >= 5m)
            .OrderByDescending(r => r.CapacityKw)
            .Take(6)
            .Select(SolarApplicationService.MapToDto)
            .ToList();

        return new AdminDashboardDto
        {
            TotalCustomers = totalCustomers,
            TotalEngineers = totalEngineers,
            TotalApplications = requests.Count,
            PendingApplications = requests.Count(r => r.Status is ApplicationStatus.Submitted or ApplicationStatus.UnderReview or ApplicationStatus.EngineerAllocated),
            ScheduledInspections = scheduledInspections,
            ActiveInstallations = installations.Count(i => i.Status != InstallationStatus.Completed),
            CompletedInstallations = installations.Count(i => i.Status == InstallationStatus.Completed),
            TotalPaymentsCollected = succeededPayments.Sum(p => p.Amount),
            TotalGreenRebateGranted = approvedQuotes.Sum(q => q.GreenRebateAmount),
            TotalInstalledCapacityKw = requests.Where(r => r.Status == ApplicationStatus.Completed).Sum(r => r.CapacityKw),
            ApplicationsByStatus = byStatus,
            HighCapacityRequests = highCapacity
        };
    }

    public async Task<CustomerDashboardDto> GetCustomerDashboardAsync(int customerUserId, CancellationToken cancellationToken = default)
    {
        var requests = await _unitOfWork.SolarRequests.Query()
            .AsNoTracking()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .Include(s => s.AssignedEngineer).ThenInclude(e => e!.User)
            .Where(s => s.Customer.UserId == customerUserId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);

        var quotes = await _unitOfWork.SolarQuotes.Query()
            .AsNoTracking()
            .Where(q => q.SolarRequest.Customer.UserId == customerUserId)
            .ToListAsync(cancellationToken);

        var payments = await _unitOfWork.Payments.Query()
            .AsNoTracking()
            .Where(p => p.Customer.UserId == customerUserId && p.Status == PaymentStatus.Succeeded)
            .ToListAsync(cancellationToken);

        var notifications = await _unitOfWork.Notifications.Query()
            .AsNoTracking()
            .Where(n => n.UserId == customerUserId && !n.IsRead)
            .OrderByDescending(n => n.CreatedAt)
            .Take(8)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                Type = n.Type,
                IsRead = n.IsRead,
                RelatedEntityType = n.RelatedEntityType,
                RelatedEntityId = n.RelatedEntityId,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new CustomerDashboardDto
        {
            TotalApplications = requests.Count,
            ActiveApplications = requests.Count(r => r.Status is not (ApplicationStatus.Completed or ApplicationStatus.Rejected or ApplicationStatus.Cancelled)),
            PendingQuotes = quotes.Count(q => q.Status == QuoteStatus.PendingCustomerApproval),
            TotalPaidAmount = payments.Sum(p => p.Amount),
            TotalRebateSavings = quotes.Where(q => q.Status is QuoteStatus.Approved or QuoteStatus.Paid).Sum(q => q.GreenRebateAmount + q.GovernmentSubsidyAmount),
            RecentApplications = requests.Take(5).Select(SolarApplicationService.MapToDto).ToList(),
            UnreadNotifications = notifications
        };
    }

    public async Task<EngineerDashboardDto> GetEngineerDashboardAsync(int engineerUserId, CancellationToken cancellationToken = default)
    {
        var inspections = await _unitOfWork.Inspections.Query()
            .AsNoTracking()
            .Include(i => i.Engineer).ThenInclude(e => e.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .Where(i => i.Engineer.UserId == engineerUserId)
            .OrderByDescending(i => i.ScheduledDate)
            .ToListAsync(cancellationToken);

        var installations = await _unitOfWork.Installations.Query()
            .AsNoTracking()
            .Include(i => i.Engineer).ThenInclude(e => e!.User)
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer).ThenInclude(c => c.User)
            .Where(i => i.Engineer != null && i.Engineer.UserId == engineerUserId)
            .OrderByDescending(i => i.ScheduledStartDate)
            .ToListAsync(cancellationToken);

        return new EngineerDashboardDto
        {
            AssignedInspectionsCount = inspections.Count(i => i.Status == InspectionStatus.Scheduled || i.Status == InspectionStatus.InProgress),
            CompletedInspectionsCount = inspections.Count(i => i.Status == InspectionStatus.Completed),
            ActiveInstallationsCount = installations.Count(i => i.Status != InstallationStatus.Completed),
            UpcomingInspections = inspections.Where(i => i.Status != InspectionStatus.Cancelled).Take(8).Select(InspectionService.MapToDto).ToList(),
            AssignedInstallations = installations.Take(8).Select(i => InstallationService.MapToDto(i, _qrCodeService)).ToList()
        };
    }

    public async Task<StaffDashboardDto> GetStaffDashboardAsync(CancellationToken cancellationToken = default)
    {
        var unassigned = await _unitOfWork.SolarRequests.Query()
            .AsNoTracking()
            .Include(s => s.Customer).ThenInclude(c => c.User)
            .Where(s => s.AssignedEngineerId == null && (s.Status == ApplicationStatus.Submitted || s.Status == ApplicationStatus.UnderReview))
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);

        var pendingQuotations = await _unitOfWork.SolarRequests.Query()
            .CountAsync(s => s.Status == ApplicationStatus.InspectionCompleted || s.Status == ApplicationStatus.Approved, cancellationToken);

        var scheduledInspections = await _unitOfWork.Inspections.Query()
            .CountAsync(i => i.Status == InspectionStatus.Scheduled || i.Status == InspectionStatus.InProgress, cancellationToken);

        var pendingInstallations = await _unitOfWork.SolarRequests.Query()
            .CountAsync(s => s.Status == ApplicationStatus.Paid, cancellationToken);

        return new StaffDashboardDto
        {
            UnassignedApplicationsCount = unassigned.Count,
            PendingQuotationsCount = pendingQuotations,
            ScheduledInspectionsCount = scheduledInspections,
            PendingInstallationsCount = pendingInstallations,
            UnassignedApplications = unassigned.Take(10).Select(SolarApplicationService.MapToDto).ToList()
        };
    }
}

public class AdminManagementService : IAdminManagementService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    public AdminManagementService(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    public async Task<PagedResult<CustomerSummaryDto>> GetCustomersAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var dbQuery = _unitOfWork.Customers.Query()
            .AsNoTracking()
            .Include(c => c.User)
            .Include(c => c.SolarRequests)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            dbQuery = dbQuery.Where(c =>
                c.User.FullName.Contains(term) ||
                c.User.Email.Contains(term) ||
                c.City.Contains(term));
        }

        dbQuery = dbQuery.OrderByDescending(c => c.CreatedAt);
        var total = await dbQuery.CountAsync(cancellationToken);
        var items = await dbQuery.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(cancellationToken);

        return new PagedResult<CustomerSummaryDto>
        {
            Items = items.Select(c => new CustomerSummaryDto
            {
                Id = c.Id,
                UserId = c.UserId,
                FullName = c.User.FullName,
                Email = c.User.Email,
                PhoneNumber = c.User.PhoneNumber,
                Address = c.Address,
                City = c.City,
                State = c.State,
                PostalCode = c.PostalCode,
                PropertyType = c.PropertyType,
                TotalApplications = c.SolarRequests.Count,
                IsActive = c.User.IsActive,
                CreatedAt = c.CreatedAt
            }).ToList(),
            TotalCount = total,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    public async Task<IReadOnlyList<EngineerSummaryDto>> GetEngineersAsync(CancellationToken cancellationToken = default)
    {
        var engineers = await _unitOfWork.Engineers.Query()
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.Inspections)
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync(cancellationToken);

        return engineers.Select(e => new EngineerSummaryDto
        {
            Id = e.Id,
            UserId = e.UserId,
            FullName = e.User.FullName,
            Email = e.User.Email,
            PhoneNumber = e.User.PhoneNumber,
            EmployeeCode = e.EmployeeCode,
            LicenseNumber = e.LicenseNumber,
            Specialization = e.Specialization,
            ServiceLocation = e.ServiceLocation,
            IsAvailable = e.IsAvailable,
            MaxConcurrentInspections = e.MaxConcurrentInspections,
            ActiveInspectionsCount = e.Inspections.Count(i => i.Status == InspectionStatus.Scheduled || i.Status == InspectionStatus.InProgress),
            YearsOfExperience = e.YearsOfExperience
        }).ToList();
    }

    public async Task<EngineerSummaryDto> CreateEngineerAsync(CreateEngineerDto dto, CancellationToken cancellationToken = default)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _unitOfWork.Users.Query().AnyAsync(u => u.Email == email, cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var code = dto.EmployeeCode.Trim().ToUpperInvariant();
        if (await _unitOfWork.Engineers.Query().AnyAsync(e => e.EmployeeCode == code, cancellationToken))
        {
            throw new ConflictException($"Employee code '{code}' already exists.");
        }

        var user = new AppUser
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PhoneNumber = dto.PhoneNumber.Trim(),
            PasswordHash = _passwordHasher.Hash(dto.Password),
            Role = UserRole.Engineer,
            IsActive = true
        };

        var engineer = new Engineer
        {
            User = user,
            EmployeeCode = code,
            LicenseNumber = dto.LicenseNumber.Trim(),
            Specialization = dto.Specialization.Trim(),
            ServiceLocation = dto.ServiceLocation.Trim(),
            MaxConcurrentInspections = dto.MaxConcurrentInspections,
            YearsOfExperience = dto.YearsOfExperience,
            IsAvailable = true
        };

        await _unitOfWork.Users.AddAsync(user, cancellationToken);
        await _unitOfWork.Engineers.AddAsync(engineer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new EngineerSummaryDto
        {
            Id = engineer.Id,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            EmployeeCode = engineer.EmployeeCode,
            LicenseNumber = engineer.LicenseNumber,
            Specialization = engineer.Specialization,
            ServiceLocation = engineer.ServiceLocation,
            IsAvailable = engineer.IsAvailable,
            MaxConcurrentInspections = engineer.MaxConcurrentInspections,
            ActiveInspectionsCount = 0,
            YearsOfExperience = engineer.YearsOfExperience
        };
    }

    public async Task<EngineerSummaryDto> UpdateEngineerAvailabilityAsync(int engineerId, UpdateEngineerAvailabilityDto dto, CancellationToken cancellationToken = default)
    {
        var engineer = await _unitOfWork.Engineers.Query()
            .Include(e => e.User)
            .Include(e => e.Inspections)
            .FirstOrDefaultAsync(e => e.Id == engineerId, cancellationToken)
            ?? throw new NotFoundException($"Engineer #{engineerId} not found.");

        engineer.IsAvailable = dto.IsAvailable;
        if (dto.MaxConcurrentInspections.HasValue) engineer.MaxConcurrentInspections = dto.MaxConcurrentInspections.Value;
        if (!string.IsNullOrWhiteSpace(dto.ServiceLocation)) engineer.ServiceLocation = dto.ServiceLocation.Trim();

        _unitOfWork.Engineers.Update(engineer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new EngineerSummaryDto
        {
            Id = engineer.Id,
            UserId = engineer.UserId,
            FullName = engineer.User.FullName,
            Email = engineer.User.Email,
            PhoneNumber = engineer.User.PhoneNumber,
            EmployeeCode = engineer.EmployeeCode,
            LicenseNumber = engineer.LicenseNumber,
            Specialization = engineer.Specialization,
            ServiceLocation = engineer.ServiceLocation,
            IsAvailable = engineer.IsAvailable,
            MaxConcurrentInspections = engineer.MaxConcurrentInspections,
            ActiveInspectionsCount = engineer.Inspections.Count(i => i.Status == InspectionStatus.Scheduled || i.Status == InspectionStatus.InProgress),
            YearsOfExperience = engineer.YearsOfExperience
        };
    }

    public async Task<IReadOnlyList<RebateRuleDto>> GetRebateRulesAsync(CancellationToken cancellationToken = default)
    {
        var rules = await _unitOfWork.RebateRules.Query()
            .AsNoTracking()
            .OrderByDescending(r => r.RebatePercentage)
            .ToListAsync(cancellationToken);

        return rules.Select(r => new RebateRuleDto
        {
            Id = r.Id,
            RuleCode = r.RuleCode,
            Name = r.Name,
            Description = r.Description,
            MinCapacityKw = r.MinCapacityKw,
            MaxCapacityKw = r.MaxCapacityKw,
            RequiredRoofDirection = r.RequiredRoofDirection,
            RebatePercentage = r.RebatePercentage,
            FixedSubsidyAmount = r.FixedSubsidyAmount,
            IsActive = r.IsActive,
            EffectiveFrom = r.EffectiveFrom
        }).ToList();
    }

    public async Task<RebateRuleDto> CreateRebateRuleAsync(CreateRebateRuleDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.MinCapacityKw > dto.MaxCapacityKw)
        {
            throw new BusinessValidationException("Minimum capacity cannot exceed maximum capacity.");
        }

        var code = dto.RuleCode.Trim().ToUpperInvariant();
        if (await _unitOfWork.RebateRules.Query().AnyAsync(r => r.RuleCode == code, cancellationToken))
        {
            throw new ConflictException($"Rebate rule code '{code}' already exists.");
        }

        var rule = new RebateRule
        {
            RuleCode = code,
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim(),
            MinCapacityKw = dto.MinCapacityKw,
            MaxCapacityKw = dto.MaxCapacityKw,
            RequiredRoofDirection = dto.RequiredRoofDirection,
            RebatePercentage = dto.RebatePercentage,
            FixedSubsidyAmount = dto.FixedSubsidyAmount,
            IsActive = dto.IsActive,
            EffectiveFrom = DateTime.UtcNow.AddDays(-1)
        };

        await _unitOfWork.RebateRules.AddAsync(rule, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RebateRuleDto
        {
            Id = rule.Id,
            RuleCode = rule.RuleCode,
            Name = rule.Name,
            Description = rule.Description,
            MinCapacityKw = rule.MinCapacityKw,
            MaxCapacityKw = rule.MaxCapacityKw,
            RequiredRoofDirection = rule.RequiredRoofDirection,
            RebatePercentage = rule.RebatePercentage,
            FixedSubsidyAmount = rule.FixedSubsidyAmount,
            IsActive = rule.IsActive,
            EffectiveFrom = rule.EffectiveFrom
        };
    }

    public async Task<RebateRuleDto> ToggleRebateRuleAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var rule = await _unitOfWork.RebateRules.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Rebate rule #{id} not found.");

        rule.IsActive = isActive;
        _unitOfWork.RebateRules.Update(rule);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RebateRuleDto
        {
            Id = rule.Id,
            RuleCode = rule.RuleCode,
            Name = rule.Name,
            Description = rule.Description,
            MinCapacityKw = rule.MinCapacityKw,
            MaxCapacityKw = rule.MaxCapacityKw,
            RequiredRoofDirection = rule.RequiredRoofDirection,
            RebatePercentage = rule.RebatePercentage,
            FixedSubsidyAmount = rule.FixedSubsidyAmount,
            IsActive = rule.IsActive,
            EffectiveFrom = rule.EffectiveFrom
        };
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var dbQuery = _unitOfWork.AuditLogs.Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            dbQuery = dbQuery.Where(a =>
                a.Action.Contains(term) ||
                a.EntityName.Contains(term) ||
                a.Details.Contains(term) ||
                a.UserEmail.Contains(term));
        }

        dbQuery = dbQuery.OrderByDescending(a => a.Timestamp);
        var total = await dbQuery.CountAsync(cancellationToken);
        var items = await dbQuery.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto>
        {
            Items = items.Select(a => new AuditLogDto
            {
                Id = a.Id,
                UserEmail = a.UserEmail,
                Action = a.Action,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                Details = a.Details,
                Timestamp = a.Timestamp
            }).ToList(),
            TotalCount = total,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }
}

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;

    public NotificationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<NotificationDto>> GetForUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var items = await _unitOfWork.Notifications.Query()
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        return items.Select(n => new NotificationDto
        {
            Id = n.Id,
            Title = n.Title,
            Message = n.Message,
            Type = n.Type,
            IsRead = n.IsRead,
            RelatedEntityType = n.RelatedEntityType,
            RelatedEntityId = n.RelatedEntityId,
            CreatedAt = n.CreatedAt
        }).ToList();
    }

    public async Task MarkAsReadAsync(int notificationId, int userId, CancellationToken cancellationToken = default)
    {
        var notification = await _unitOfWork.Notifications.GetByIdAsync(notificationId, cancellationToken)
            ?? throw new NotFoundException($"Notification #{notificationId} not found.");

        if (notification.UserId != userId)
        {
            throw new ForbiddenAccessException("Cannot modify another user's notification.");
        }

        notification.IsRead = true;
        _unitOfWork.Notifications.Update(notification);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task CreateNotificationAsync(int userId, string title, string message, NotificationType type, string? entityType = null, int? entityId = null, CancellationToken cancellationToken = default)
    {
        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            RelatedEntityType = entityType,
            RelatedEntityId = entityId
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> GenerateMaintenanceRemindersAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddDays(14);
        var dueInstallations = await _unitOfWork.Installations.Query()
            .Include(i => i.SolarRequest).ThenInclude(s => s.Customer)
            .Where(i => i.Status == InstallationStatus.Completed &&
                        i.MaintenanceReminderDate.HasValue &&
                        i.MaintenanceReminderDate.Value <= cutoff)
            .ToListAsync(cancellationToken);

        var created = 0;
        foreach (var inst in dueInstallations)
        {
            var marker = $"Maintenance Check Due ({inst.SolarRequest.ApplicationNumber})";
            var alreadySent = await _unitOfWork.Notifications.Query()
                .AnyAsync(n => n.UserId == inst.SolarRequest.Customer.UserId &&
                               n.Type == NotificationType.MaintenanceReminder &&
                               n.Title == marker,
                    cancellationToken);
            if (!alreadySent)
            {
                await _unitOfWork.Notifications.AddAsync(new Notification
                {
                    UserId = inst.SolarRequest.Customer.UserId,
                    Title = marker,
                    Message = $"Your {inst.SolarRequest.CapacityKw} kW solar array is due for its scheduled panel cleaning & inverter health check.",
                    Type = NotificationType.MaintenanceReminder,
                    RelatedEntityType = nameof(Installation),
                    RelatedEntityId = inst.Id
                }, cancellationToken);

                inst.MaintenanceReminderDate = DateTime.UtcNow.AddMonths(6);
                _unitOfWork.Installations.Update(inst);
                created++;
            }
        }

        if (created > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return created;
    }
}
