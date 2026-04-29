using FluentValidation;
using InventoryHold.Contracts.Requests;
using InventoryHold.Contracts.Responses;
using InventoryHold.Domain.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventoryHold.WebApi.Controllers;

[ApiController]
[Route("api/holds")]
public sealed class HoldsController : ControllerBase
{
    private readonly IHoldService _holds;
    private readonly IValidator<CreateHoldRequest> _validator;

    public HoldsController(IHoldService holds, IValidator<CreateHoldRequest> validator)
    {
        _holds = holds;
        _validator = validator;
    }

    [HttpPost]
    [ProducesResponseType(typeof(HoldResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateHoldRequest request, CancellationToken ct)
    {
        var result = await _validator.ValidateAsync(request, ct);
        if (!result.IsValid) throw new ValidationException(result.Errors);

        var response = await _holds.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { holdId = response.Id }, response);
    }

    [HttpGet("{holdId}")]
    [ProducesResponseType(typeof(HoldResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HoldResponse>> GetById([FromRoute] string holdId, CancellationToken ct)
    {
        var response = await _holds.GetAsync(holdId, ct);
        return Ok(response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<HoldResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HoldResponse>>> GetActive(CancellationToken ct)
    {
        var response = await _holds.GetActiveAsync(ct);
        return Ok(response);
    }

    [HttpDelete("{holdId}")]
    [ProducesResponseType(typeof(HoldResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status410Gone)]
    public async Task<ActionResult<HoldResponse>> Release([FromRoute] string holdId, CancellationToken ct)
    {
        var response = await _holds.ReleaseAsync(holdId, ct);
        return Ok(response);
    }
}
