using GreenGrid.API.Extensions;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GreenGrid.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly INotificationService _notificationService;

    public DashboardController(IDashboardService dashboardService, INotificationService notificationService)
    {
        _dashboardService = dashboardService;
        _notificationService = notificationService;
    }

    [HttpGet("admin")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<AdminDashboardDto>> GetAdminDashboard(CancellationToken cancellationToken)
        => Ok(await _dashboardService.GetAdminDashboardAsync(cancellationToken));

    [HttpGet("customer")]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<ActionResult<CustomerDashboardDto>> GetCustomerDashboard(CancellationToken cancellationToken)
        => Ok(await _dashboardService.GetCustomerDashboardAsync(User.GetUserId(), cancellationToken));

    [HttpGet("engineer")]
    [Authorize(Policy = "EngineerOrAbove")]
    public async Task<ActionResult<EngineerDashboardDto>> GetEngineerDashboard(CancellationToken cancellationToken)
        => Ok(await _dashboardService.GetEngineerDashboardAsync(User.GetUserId(), cancellationToken));

    [HttpGet("staff")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<ActionResult<StaffDashboardDto>> GetStaffDashboard(CancellationToken cancellationToken)
        => Ok(await _dashboardService.GetStaffDashboardAsync(cancellationToken));

    [HttpGet("notifications")]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetNotifications(CancellationToken cancellationToken)
        => Ok(await _notificationService.GetForUserAsync(User.GetUserId(), cancellationToken));

    [HttpPatch("notifications/{id:int}/read")]
    public async Task<IActionResult> MarkNotificationRead(int id, CancellationToken cancellationToken)
    {
        await _notificationService.MarkAsReadAsync(id, User.GetUserId(), cancellationToken);
        return NoContent();
    }
}
