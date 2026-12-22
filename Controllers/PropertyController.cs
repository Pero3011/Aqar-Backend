using System.Security.Claims;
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

        [AllowAnonymous]
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<PropertyDetailsResponse>> GetPropertyById(Guid id)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            Guid? userId = Guid.TryParse(userIdClaim, out var parsed) ? parsed : null;

            var property = await _propertyService.GetPropertyByIdAsync(id, userId);
            if (property == null)
                return NotFound(new { message = "Property not found." });

            return Ok(property);
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}/similar")]
        public async Task<ActionResult<List<PropertyResponse>>> GetSimilarProperties(Guid id)
        {
            var properties = await _propertyService.GetSimilarPropertiesAsync(id);
            return Ok(properties);
        }

    }
}
