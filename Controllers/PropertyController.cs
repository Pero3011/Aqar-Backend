using Microsoft.AspNetCore.Mvc;
using Aqar.API.DTOs;
using Aqar.API.Services;
using Microsoft.AspNetCore.Authorization;
using static Aqar.API.DTOs.PropertyResult;

namespace Aqar.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PropertyController : ControllerBase
    {
        private readonly IPropertyService _propertyService;

        public PropertyController(IPropertyService service)
        {
            _propertyService = service;
        }

        [Authorize(Policy = "RequireAdmin")]
        [HttpPost("addProperty")]
        public async Task<ActionResult<PropertyResponse>> addProperty(AddPropertyRequest request)
        {
            var result = await _propertyService.AddPropertyAsync(request);

            if (!result.IsSuccess)
            {
                return result.ErrorType == PropertyErrorType.BadRequest
                    ? BadRequest(new { message = result.ErrorMessage })
                    : Conflict(new { message = result.ErrorMessage });
            }


            return CreatedAtAction(nameof(addProperty), new { id = result.Data!.PropertyId }, result.Data);
        }

        [AllowAnonymous]
        [HttpGet("GetProperties")]
        public async Task<IActionResult> GetProperties([FromQuery] PropertyFilter filter)
        {
            var properties = await _propertyService.GetPropertiesAsync(filter);
            if (properties.Count() == 0)
                return NotFound("No Properties Found.");
            return Ok(properties);
        }

    }
}
