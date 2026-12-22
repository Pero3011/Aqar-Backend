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
        private readonly IWebHostEnvironment _env;
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg"
        };
        private const long MaxImageBytes = 10 * 1024 * 1024;

        public PropertyController(IPropertyService service, IWebHostEnvironment env)
        {
            _propertyService = service;
            _env = env;
        }

        [Authorize(Policy = "RequireAdmin")]
        [HttpPost("upload-image")]
        public async Task<ActionResult<object>> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Please select an image file." });

            if (file.Length > MaxImageBytes)
                return BadRequest(new { message = "Image size must not exceed 10 MB." });

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
                return BadRequest(new { message = "Unsupported image format. Allowed: jpg, jpeg, png, webp, gif, svg." });

            if (string.IsNullOrWhiteSpace(file.ContentType) ||
                !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = "Invalid image content type." });
            }

            var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
                ? Path.Combine(_env.ContentRootPath, "wwwroot")
                : _env.WebRootPath;

            var uploadsDir = Path.Combine(webRoot, "uploads", "properties");
            Directory.CreateDirectory(uploadsDir);

            var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var filePath = Path.Combine(uploadsDir, fileName);

            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return Ok(new { url = $"/uploads/properties/{fileName}" });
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
