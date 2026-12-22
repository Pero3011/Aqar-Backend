using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services
{
    public interface IFavoriteService
    {
        Task<bool> AddAsync(Guid userId, Guid propertyId);
        Task<bool> RemoveAsync(Guid userId, Guid propertyId);
        Task<List<FavoriteResponse>> GetMineAsync(Guid userId);
    }

    public class FavoriteService : IFavoriteService
    {
        private readonly AqarDbContext _context;

        public FavoriteService(AqarDbContext context)
        {
            _context = context;
        }

        public async Task<bool> AddAsync(Guid userId, Guid propertyId)
        {
            var propertyExists = await _context.Properties.AnyAsync(p => p.PropertyId == propertyId);
            var favoriteExists = await _context.Favorites.AnyAsync(f => f.UserId == userId && f.PropertyId == propertyId);

            if (!propertyExists)
                return false;

            if (favoriteExists)
                return true;

            var favorite = new Favorite
            {
                FavoriteId = Guid.NewGuid(),
                UserId = userId,
                PropertyId = propertyId,
                SavedAt = DateTime.UtcNow
            };
            _context.Favorites.Add(favorite);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveAsync(Guid userId, Guid propertyId)
        {
            var favorite = await _context.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.PropertyId == propertyId);
            if (favorite == null)
                return false;

            _context.Favorites.Remove(favorite);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<FavoriteResponse>> GetMineAsync(Guid userId)
        {
            return await _context.Favorites
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.SavedAt)
                .Select(f => new FavoriteResponse(
                    f.PropertyId,
                    f.Property.Title,
                    f.Property.City,
                    f.Property.MonthlyPrice,
                    f.Property.Bedrooms,
                    f.SavedAt))
                .ToListAsync();
        }
    }
}