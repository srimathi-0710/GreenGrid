using GreenGrid.API.Extensions;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GreenGrid.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InstallationsController : ControllerBase
{
    private readonly IInstallationService _installationService;

    public InstallationsController(IInstallationService installationService)
    {
        _installationService = installationService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InstallationDto>>> GetInstallations(CancellationToken cancellationToken)
    {
        var items = await _installationService.GetInstallationsAsync(User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InstallationDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await _installationService.GetInstallationByIdAsync(id, User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(item);
    }

    [HttpPost("schedule")]
    [Authorize(Policy = "StaffOrAdmin")]
    [ProducesResponseType(typeof(InstallationDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<InstallationDto>> Schedule([FromBody] ScheduleInstallationDto dto, CancellationToken cancellationToken)
    {
        var created = await _installationService.ScheduleInstallationAsync(dto, User.GetUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}/progress")]
    [Authorize(Policy = "EngineerOrAbove")]
    public async Task<ActionResult<InstallationDto>> UpdateProgress(int id, [FromBody] UpdateInstallationProgressDto dto, CancellationToken cancellationToken)
    {
        var updated = await _installationService.UpdateProgressAsync(id, dto, User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(updated);
    }

    [HttpGet("verify/{qrCode}")]
    [AllowAnonymous]
    public async Task<ActionResult<InstallationDto>> VerifyQrCode(string qrCode, CancellationToken cancellationToken)
    {
        var result = await _installationService.VerifyByQrCodeAsync(qrCode, cancellationToken);
        return result is null ? NotFound(new { error = "QR verification code not found." }) : Ok(result);
    }
}
