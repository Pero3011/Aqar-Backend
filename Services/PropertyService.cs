using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services
{
    public interface IPropertyService
    {
        Task<PropertyResult> AddPropertyAsync(AddPropertyRequest request);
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

            var response = new PropertyResponse(property.PropertyId, property.Title);
            return PropertyResult.Success(response);
        }
    }
}