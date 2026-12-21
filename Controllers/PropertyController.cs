using Microsoft.AspNetCore.Mvc;
using Aqar.API.DTOs;
using Aqar.API.Services;
using Microsoft.AspNetCore.Authorization;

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
                return Conflict(new { message = result.ErrorMessage });


            return CreatedAtAction(nameof(addProperty), new { id = result.Data!.PropertyId }, result.Data);
        }
        

    }
}
