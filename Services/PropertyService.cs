using Aqar.API.Data;
using Aqar.API.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services
{
    public interface IPropertyService
    {
        Task<List<PropertyResponse>> GetAllAsync(PropertyFilter filter);
    }

    public class PropertyService : IPropertyService
    {
        private readonly AqarDbContext _context;

        public PropertyService(AqarDbContext context)
        {
            _context = context;
        }

        public async Task<List<PropertyResponse>> GetAllAsync(PropertyFilter filter)
        {
            var query = _context.Properties.AsQueryable();

            // Filter: each one is added only if the user sent it
            if (!string.IsNullOrWhiteSpace(filter.City))
                query = query.Where(p => p.City == filter.City);

            if (filter.MinPrice != null)
                query = query.Where(p => p.MonthlyPrice >= filter.MinPrice);

            if (filter.MaxPrice != null)
                query = query.Where(p => p.MonthlyPrice <= filter.MaxPrice);

            if (filter.Bedrooms != null)
                query = query.Where(p => p.Bedrooms == filter.Bedrooms);

            // Sort: newest first, unless the user asked for something else
            query = filter.Sort switch
            {
                "price-asc" => query.OrderBy(p => p.MonthlyPrice),
                "price-desc" => query.OrderByDescending(p => p.MonthlyPrice),
                _ => query.OrderByDescending(p => p.CreatedAt)
            };

            // Only here do we actually ask the database
            return await query
                .Select(p => new PropertyResponse(
                    p.PropertyId,
                    p.Title,
                    p.City,
                    p.Neighborhood,
                    p.MonthlyPrice,
                    p.Bedrooms,
                    p.AreaSqm,
                    p.ImgUrl,
                    p.CreatedAt))
                .ToListAsync();
        }
    }
}