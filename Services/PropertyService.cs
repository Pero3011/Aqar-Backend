using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Models;

using Microsoft.EntityFrameworkCore;
using static Aqar.API.DTOs.PropertyResult;

namespace Aqar.API.Services
{
    public interface IPropertyService
    {
        Task<PropertyResult> AddPropertyAsync(AddPropertyRequest request);
        Task<List<PropertyResponse>> GetPropertiesAsync();
        Task<List<PropertyResponse>> GetAllAsync(PropertyFilter filter);
    }

    public class PropertyService : IPropertyService
    {
        private readonly AqarDbContext _context;

        public PropertyService(
            AqarDbContext context)
        {
            _context = context;
        }

        public async Task<PropertyResult> AddPropertyAsync(AddPropertyRequest request)
        {
            var titleExists = await _context.Properties.AnyAsync(p => p.Title == request.Title);
            if (titleExists)
                return PropertyResult.Failure("Title already exist", PropertyErrorType.Conflict);

            var property = new Property
            {
                PropertyId = Guid.NewGuid(),
                Title = request.Title,
                Description = request.Description,
                City = request.City,
                Neighborhood = request.Neighborhood,
                PropertyStatus = request.PropertyStatus,
                ImgUrl = request.ImgUrl,
                AreaSqm = request.AreaSqm,
                MonthlyPrice = request.MonthlyPrice,
                Bedrooms = request.Bedrooms

            };

            _context.Properties.Add(property);
            await _context.SaveChangesAsync();

            var response = new PropertyResponse(property.PropertyId, property.Title,property.Description,property.City,property.Neighborhood,property.MonthlyPrice,property.Bedrooms, property.AreaSqm,property.ImgUrl,property.PropertyStatus,property.CreatedAt);
            return PropertyResult.Success(response);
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
                    p.Description,
                    p.City,
                    p.Neighborhood,
                    p.MonthlyPrice,
                    p.Bedrooms,
                    p.AreaSqm,
                    p.ImgUrl,
                    p.PropertyStatus,
                    p.CreatedAt))
                .ToListAsync();
        }

        public async Task<List<PropertyResponse>> GetPropertiesAsync()
        {
            var properties = await _context.Properties
                .Select(p => new PropertyResponse(
                    p.PropertyId,
                    p.Title,
                    p.Description,
                    p.City,
                    p.Neighborhood,
                    p.MonthlyPrice,
                    p.Bedrooms,
                    p.AreaSqm,
                    p.ImgUrl,
                    p.PropertyStatus,
                    p.CreatedAt))
                .ToListAsync();

            return properties;
        }
    }
}