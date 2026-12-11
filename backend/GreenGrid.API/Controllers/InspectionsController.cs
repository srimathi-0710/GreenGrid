using GreenGrid.API.Extensions;
using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GreenGrid.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InspectionsController : ControllerBase
{
    private readonly IInspectionService _inspectionService;
    private readonly IWebHostEnvironment _environment;

    public InspectionsController(IInspectionService inspectionService, IWebHostEnvironment environment)
    {
        _inspectionService = inspectionService;
        _environment = environment;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<InspectionDto>>> GetInspections(
        [FromQuery] PaginationQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _inspectionService.GetInspectionsAsync(User.GetUserId(), User.GetRole(), query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InspectionDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _inspectionService.GetInspectionByIdAsync(id, User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("schedule")]
    [Authorize(Policy = "StaffOrAdmin")]
    [ProducesResponseType(typeof(InspectionDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<InspectionDto>> Schedule([FromBody] ScheduleInspectionDto dto, CancellationToken cancellationToken)
    {
        var created = await _inspectionService.ScheduleInspectionAsync(dto, User.GetUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = "EngineerOrAbove")]
    public async Task<ActionResult<InspectionDto>> UpdateStatus(int id, [FromBody] UpdateInspectionStatusDto dto, CancellationToken cancellationToken)
    {
        var updated = await _inspectionService.UpdateStatusAsync(id, dto, User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:int}/report")]
    [Authorize(Policy = "EngineerOrAbove")]
    public async Task<ActionResult<InspectionDto>> SubmitReport(int id, [FromBody] SubmitInspectionReportDto dto, CancellationToken cancellationToken)
    {
        var updated = await _inspectionService.SubmitReportAsync(id, dto, User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:int}/photos")]
    [Authorize(Policy = "EngineerOrAbove")]
    [RequestSizeLimit(10_485_760)]
    public async Task<ActionResult<InspectionDto>> UploadPhoto(int id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { error = "Please select a valid photo." });
        }

        var allowed = new[] { ".png", ".jpg", ".jpeg", ".webp" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext))
        {
            return BadRequest(new { error = "Only PNG, JPG, JPEG, and WEBP image files are allowed." });
        }

        var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var uploadDir = Path.Combine(webRoot, "uploads", "inspections", id.ToString());
        Directory.CreateDirectory(uploadDir);

        var safeFileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadDir, safeFileName);
        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var relativePath = $"/uploads/inspections/{id}/{safeFileName}";
        var updated = await _inspectionService.AttachPhotoAsync(id, relativePath, User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(updated);
    }
}
