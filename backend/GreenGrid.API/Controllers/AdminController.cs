using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GreenGrid.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "StaffOrAdmin")]
public class AdminController : ControllerBase
{
    private readonly IAdminManagementService _adminService;
    private readonly ISolarSqlReportService _sqlReportService;
    private readonly INotificationService _notificationService;

    public AdminController(
        IAdminManagementService adminService,
        ISolarSqlReportService sqlReportService,
        INotificationService notificationService)
    {
        _adminService = adminService;
        _sqlReportService = sqlReportService;
        _notificationService = notificationService;
    }

    [HttpGet("customers")]
    public async Task<ActionResult<PagedResult<CustomerSummaryDto>>> GetCustomers(
        [FromQuery] PaginationQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await _adminService.GetCustomersAsync(query, cancellationToken));
    }

    [HttpGet("engineers")]
    public async Task<ActionResult<IReadOnlyList<EngineerSummaryDto>>> GetEngineers(CancellationToken cancellationToken)
    {
        return Ok(await _adminService.GetEngineersAsync(cancellationToken));
    }

    [HttpPost("engineers")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<EngineerSummaryDto>> CreateEngineer([FromBody] CreateEngineerDto dto, CancellationToken cancellationToken)
    {
        var created = await _adminService.CreateEngineerAsync(dto, cancellationToken);
        return Created($"/api/admin/engineers/{created.Id}", created);
    }

    [HttpPatch("engineers/{engineerId:int}/availability")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<EngineerSummaryDto>> UpdateEngineerAvailability(
        int engineerId,
        [FromBody] UpdateEngineerAvailabilityDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _adminService.UpdateEngineerAvailabilityAsync(engineerId, dto, cancellationToken));
    }

    [HttpGet("rebate-rules")]
    public async Task<ActionResult<IReadOnlyList<RebateRuleDto>>> GetRebateRules(CancellationToken cancellationToken)
    {
        return Ok(await _adminService.GetRebateRulesAsync(cancellationToken));
    }

    [HttpPost("rebate-rules")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<RebateRuleDto>> CreateRebateRule([FromBody] CreateRebateRuleDto dto, CancellationToken cancellationToken)
    {
        var created = await _adminService.CreateRebateRuleAsync(dto, cancellationToken);
        return Created($"/api/admin/rebate-rules/{created.Id}", created);
    }

    [HttpPatch("rebate-rules/{id:int}/toggle")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<RebateRuleDto>> ToggleRebateRule(int id, [FromQuery] bool isActive, CancellationToken cancellationToken)
    {
        return Ok(await _adminService.ToggleRebateRuleAsync(id, isActive, cancellationToken));
    }

    [HttpGet("audit-logs")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> GetAuditLogs([FromQuery] PaginationQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _adminService.GetAuditLogsAsync(query, cancellationToken));
    }

    [HttpGet("reports/full")]
    public async Task<ActionResult<IReadOnlyList<SolarApplicationFullReportDto>>> GetAdoNetFullReport(
        [FromQuery] string? status,
        [FromQuery] decimal? minCapacityKw,
        CancellationToken cancellationToken)
    {
        return Ok(await _sqlReportService.GetFullApplicationReportViaAdoNetAsync(status, minCapacityKw, cancellationToken));
    }

    [HttpGet("reports/sql-rebate")]
    public async Task<ActionResult<object>> CalculateSqlRebate(
        [FromQuery] decimal capacityKw,
        [FromQuery] int roofDirection,
        [FromQuery] decimal grossCost,
        CancellationToken cancellationToken)
    {
        var rebate = await _sqlReportService.CalculateGreenRebateViaSqlFunctionAsync(capacityKw, roofDirection, grossCost, cancellationToken);
        return Ok(new { capacityKw, roofDirection, grossCost, sqlComputedGreenRebate = rebate });
    }

    [HttpPost("maintenance-reminders/run")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<object>> RunMaintenanceReminders(CancellationToken cancellationToken)
    {
        var count = await _notificationService.GenerateMaintenanceRemindersAsync(cancellationToken);
        return Ok(new { remindersGenerated = count });
    }
}
