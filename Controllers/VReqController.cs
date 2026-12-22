using Aqar.API.DTOs;
using Aqar.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aqar.API.Controllers;

[Authorize(Policy = "RequireAdmin")]
[ApiController]
[Route("api/[controller]")]
public class VReqController : ControllerBase
{
    private readonly IVReqService _vReqService;

    public VReqController(IVReqService vReqService)
    {
        _vReqService = vReqService;
    }

    // GET /api/VReq/all
    [HttpGet("all")]
    public async Task<ActionResult<List<VReqResponse>>> GetAllRequest()
    {
        var requests = await _vReqService.GetAllRequest();
        return Ok(requests);
    }

    // GET /api/VReq/filter?status=Pending&search=karim&city=Cairo&sort=slot_earliest
    [HttpGet("filter")]
    public async Task<ActionResult<List<VReqResponse>>> FilterRequest([FromQuery] VReqFilter filter)
    {
        var requests = await _vReqService.FilterRequest(filter);
        return Ok(requests);
    }
}