using Aqar.API.DTOs;
using Aqar.API.Services;
using Microsoft.AspNetCore.Mvc;
using static Aqar.API.DTOs.PropertyResult;

namespace Aqar.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PropertiesController : ControllerBase
    {
        private readonly IPropertyService _propertyService;

        public PropertiesController(IPropertyService propertyService)
        {
            _propertyService = propertyService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] PropertyFilter filter)
        {
            var properties = await _propertyService.GetAllAsync(filter);
            return Ok(properties);
        }
    }
}