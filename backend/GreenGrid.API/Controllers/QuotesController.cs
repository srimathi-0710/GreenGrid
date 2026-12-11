using GreenGrid.API.Extensions;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GreenGrid.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class QuotesController : ControllerBase
{
    private readonly IQuoteService _quoteService;

    public QuotesController(IQuoteService quoteService)
    {
        _quoteService = quoteService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SolarQuoteDto>>> GetQuotes(
        [FromQuery] int? solarRequestId,
        CancellationToken cancellationToken)
    {
        var items = await _quoteService.GetQuotesAsync(User.GetUserId(), User.GetRole(), solarRequestId, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SolarQuoteDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var quote = await _quoteService.GetQuoteByIdAsync(id, User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(quote);
    }

    [HttpPost]
    [Authorize(Policy = "StaffOrAdmin")]
    [ProducesResponseType(typeof(SolarQuoteDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<SolarQuoteDto>> Generate([FromBody] CreateSolarQuoteDto dto, CancellationToken cancellationToken)
    {
        var quote = await _quoteService.GenerateQuoteAsync(dto, User.GetUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = quote.Id }, quote);
    }

    [HttpPost("{id:int}/respond")]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<ActionResult<SolarQuoteDto>> CustomerRespond(
        int id,
        [FromQuery] bool accept = true,
        CancellationToken cancellationToken = default)
    {
        var updated = await _quoteService.CustomerRespondToQuoteAsync(id, accept, User.GetUserId(), cancellationToken);
        return Ok(updated);
    }
}
