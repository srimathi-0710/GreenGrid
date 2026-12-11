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
public class ApplicationsController : ControllerBase
{
    private readonly ISolarApplicationService _applicationService;
    private readonly ISolarSavingsService _savingsService;
    private readonly IWebHostEnvironment _environment;

    public ApplicationsController(
        ISolarApplicationService applicationService,
        ISolarSavingsService savingsService,
        IWebHostEnvironment environment)
    {
        _applicationService = applicationService;
        _savingsService = savingsService;
        _environment = environment;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<SolarRequestDto>>> GetApplications(
        [FromQuery] SolarRequestFilterQuery filter,
        CancellationToken cancellationToken)
    {
        var result = await _applicationService.GetApplicationsAsync(User.GetUserId(), User.GetRole(), filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("high-capacity")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<ActionResult<IReadOnlyList<SolarRequestDto>>> GetHighCapacity(
        [FromQuery] decimal minCapacityKw = 5m,
        CancellationToken cancellationToken = default)
    {
        var items = await _applicationService.GetHighCapacityRequestsAsync(minCapacityKw, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SolarRequestDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await _applicationService.GetApplicationByIdAsync(id, User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(item);
    }

    [HttpPost]
    [Authorize(Policy = "CustomerOnly")]
    [ProducesResponseType(typeof(SolarRequestDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<SolarRequestDto>> Create([FromBody] CreateSolarRequestDto dto, CancellationToken cancellationToken)
    {
        var created = await _applicationService.CreateApplicationAsync(User.GetUserId(), dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/documents")]
    [RequestSizeLimit(10_485_760)]
    public async Task<ActionResult<SolarRequestDto>> UploadDocument(int id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { error = "Please select a valid file." });
        }

        var allowedExtensions = new[] { ".pdf", ".png", ".jpg", ".jpeg", ".webp" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext))
        {
            return BadRequest(new { error = "Only PDF, PNG, JPG, JPEG, and WEBP files are allowed." });
        }

        var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var uploadDir = Path.Combine(webRoot, "uploads", "applications", id.ToString());
        Directory.CreateDirectory(uploadDir);

        var safeFileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadDir, safeFileName);
        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var relativePath = $"/uploads/applications/{id}/{safeFileName}";
        var updated = await _applicationService.AttachDocumentAsync(id, User.GetUserId(), User.GetRole(), relativePath, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("allocate-engineer")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<ActionResult<SolarRequestDto>> AllocateEngineer([FromBody] AllocateEngineerDto dto, CancellationToken cancellationToken)
    {
        var result = await _applicationService.AllocateEngineerAsync(dto, User.GetUserId(), cancellationToken);
        return Ok(result);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<ActionResult<SolarRequestDto>> TransitionStatus(int id, [FromBody] UpdateApplicationStatusDto dto, CancellationToken cancellationToken)
    {
        var result = await _applicationService.TransitionStatusAsync(id, dto, User.GetUserId(), User.GetEmail(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<SolarRequestDto>> Approve(int id, CancellationToken cancellationToken)
    {
        var result = await _applicationService.ApproveApplicationAsync(id, User.GetUserId(), User.GetEmail(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<ActionResult<SolarRequestDto>> Reject(int id, [FromBody] RejectApplicationDto dto, CancellationToken cancellationToken)
    {
        var result = await _applicationService.RejectApplicationAsync(id, dto, User.GetUserId(), User.GetEmail(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("savings-predictor")]
    [AllowAnonymous]
    public ActionResult<SolarSavingsPredictionResponse> PredictSavings([FromBody] SolarSavingsPredictionRequest request)
    {
        return Ok(_savingsService.PredictSavings(request));
    }
}
