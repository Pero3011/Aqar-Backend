using System.Security.Claims;
using Aqar.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aqar.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class FavoritesController : ControllerBase
    {
        private readonly IFavoriteService _favoriteService;

        public FavoritesController(IFavoriteService favoriteService)
        {
            _favoriteService = favoriteService;
        }

        [HttpGet]
        public async Task<IActionResult> GetMyFavorites()
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var favorites = await _favoriteService.GetMineAsync(userId);

            return Ok(favorites);
        }

        [HttpPut("{propertyId:guid}")]
        public async Task<IActionResult> AddFavorite(Guid propertyId)
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var result = await _favoriteService.AddAsync(userId, propertyId);
            if (!result)
                return NotFound(new { message = "Property not found." });

            return Ok(new { message = "Property added to favorites." });
        }

        [HttpDelete("{propertyId:guid}")]
        public async Task<IActionResult> RemoveFavorite(Guid propertyId)
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var result = await _favoriteService.RemoveAsync(userId, propertyId);
            if (!result)
                return NotFound(new { message = "Favorite not found." });

            return Ok(new { message = "Property removed from favorites." });
        }
    }
}