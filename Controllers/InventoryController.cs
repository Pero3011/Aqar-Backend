using Microsoft.AspNetCore.Mvc;
using Aqar.API.DTOs;
using Aqar.API.Services;
using Microsoft.AspNetCore.Authorization;

namespace Aqar.API.Controllers;


[Authorize(Policy = "RequireAdmin")]
[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly IInvService _invService;

    public InventoryController(IInvService invService)
    {
        _invService = invService;
    }

    [HttpGet("properties")]
    public async Task<ActionResult<List<InventoryPropResponse>>> GetAllProp()
    {
        var properties = await _invService.GetAllProp();
        return Ok(properties);
    }

    [HttpPatch("properties/{id:guid}/status")]
    public async Task<IActionResult> UpdatePropState(Guid id, [FromBody] UpdatePropStateRequest request)
    {
        // trust the route id as the source of truth
        var result = await _invService.UpdatePropState(id, request.PropertyStatus);

        if (!result.IsSuccess)
            return NotFound(new { message = result.ErrorMessage });

        return NoContent();
    }
}