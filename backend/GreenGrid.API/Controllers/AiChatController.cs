using System.Security.Claims;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GreenGrid.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AiChatController : ControllerBase
{
    private readonly IAiChatService _aiChatService;

    public AiChatController(IAiChatService aiChatService)
    {
        _aiChatService = aiChatService;
    }

    [HttpPost("ask")]
    [AllowAnonymous]
    public async Task<ActionResult<AiChatResponseDto>> Ask([FromBody] AiChatRequestDto request, CancellationToken cancellationToken)
    {
        int? userId = null;
        UserRole? role = null;

        if (User.Identity?.IsAuthenticated == true)
        {
            var idRaw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (int.TryParse(idRaw, out var parsedId))
            {
                userId = parsedId;
            }

            var roleRaw = User.FindFirstValue(ClaimTypes.Role);
            if (Enum.TryParse<UserRole>(roleRaw, out var parsedRole))
            {
                role = parsedRole;
            }
        }

        var response = await _aiChatService.AskAsync(request, userId, role, cancellationToken);
        return Ok(response);
    }

    [HttpGet("knowledge")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<ActionResult<IReadOnlyList<KnowledgeDocumentDto>>> GetKnowledgeDocuments(CancellationToken cancellationToken)
    {
        return Ok(await _aiChatService.GetKnowledgeDocumentsAsync(cancellationToken));
    }

    [HttpPost("knowledge")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<KnowledgeDocumentDto>> IngestKnowledgeDocument(
        [FromBody] CreateKnowledgeDocumentDto dto,
        CancellationToken cancellationToken)
    {
        var doc = await _aiChatService.IngestDocumentAsync(dto, cancellationToken);
        return Created($"/api/aichat/knowledge/{doc.Id}", doc);
    }
}
