using System.Security.Claims;
using Aqar.API.DTOs;
using Aqar.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aqar.API.Controllers
{
    [ApiController]
    [Route("api/properties/{propertyId:guid}/reviews")]
    public class ReviewsController : ControllerBase
    {
        private readonly IReviewService _reviewService;

        public ReviewsController(IReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        // GET /api/properties/{propertyId}/reviews
        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult<PropertyReviewsResponse>> GetByProperty(Guid propertyId)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            Guid? userId = Guid.TryParse(userIdClaim, out var parsed) ? parsed : null;

            var result = await _reviewService.GetPropertyReviewsAsync(propertyId, userId);
            if (result == null)
                return NotFound(new { message = "Property not found." });

            return Ok(result);
        }

        // POST /api/properties/{propertyId}/reviews
        [Authorize]
        [HttpPost]
        public async Task<ActionResult<ReviewResponse>> Create(Guid propertyId, CreateReviewRequest request)
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var result = await _reviewService.AddReviewAsync(userId, propertyId, request);
            if (!result.IsSuccess)
            {
                return result.ErrorType switch
                {
                    ReviewErrorType.NotFound => NotFound(new { message = result.ErrorMessage }),
                    ReviewErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = result.ErrorMessage }),
                    ReviewErrorType.Conflict => Conflict(new { message = result.ErrorMessage }),
                    _ => BadRequest(new { message = result.ErrorMessage })
                };
            }

            return CreatedAtAction(nameof(GetByProperty), new { propertyId }, result.Data);
        }
    }
}
