using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Enums;
using Aqar.API.Models;

using Microsoft.EntityFrameworkCore;
using static Aqar.API.DTOs.PropertyResult;

namespace Aqar.API.Services
{
    public interface IPropertyService
    {
        Task<PropertyResult> AddPropertyAsync(AddPropertyRequest request);
        Task<List<PropertyResponse>> GetPropertiesAsync(PropertyFilter filter);
        Task<PropertyDetailsResponse?> GetPropertyByIdAsync(Guid propertyId, Guid? userId = null);
        Task<List<PropertyResponse>> GetSimilarPropertiesAsync(Guid propertyId, int limit = 3);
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
            if (!Enum.IsDefined(request.PropertyStatus))
                return Failure("Invalid property status. Allowed values are: Available, Rented.", PropertyErrorType.BadRequest);

            var titleExists = await _context.Properties.AnyAsync(p => p.Title == request.Title);
            if (titleExists)
                return Failure("Title already exist", PropertyErrorType.Conflict);

            var property = new Property
            {
                PropertyId = Guid.NewGuid(),
                Title = request.Title,
                Description = request.Description,
                City = request.City,
                Neighborhood = request.Neighborhood,
                PropertyStatus = request.PropertyStatus,
                ImgUrl = request.ImgUrl,
                GalleryImages = request.GalleryImages ?? new List<string>(),
                TourPanoramaUrl = request.TourPanoramaUrl,
                TourPanoramaAlt = request.TourPanoramaAlt,
                AreaSqm = request.AreaSqm,
                MonthlyPrice = request.MonthlyPrice,
                Bedrooms = request.Bedrooms

            };

            _context.Properties.Add(property);
            await _context.SaveChangesAsync();

            var response = new PropertyResponse(property.PropertyId, property.Title,property.Description,property.City,property.Neighborhood,property.MonthlyPrice,property.Bedrooms, property.AreaSqm,property.ImgUrl,property.PropertyStatus,property.CreatedAt);
            return Success(response);
        }

        public async Task<List<PropertyResponse>> GetPropertiesAsync(PropertyFilter filter)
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

        public async Task<PropertyDetailsResponse?> GetPropertyByIdAsync(Guid propertyId, Guid? userId = null)
        {
            var property = await _context.Properties
                .AsNoTracking()
                .Where(p => p.PropertyId == propertyId)
                .Select(p => new
                {
                    p.PropertyId,
                    p.Title,
                    p.Description,
                    p.City,
                    p.Neighborhood,
                    p.MonthlyPrice,
                    p.Bedrooms,
                    p.AreaSqm,
                    p.ImgUrl,
                    p.GalleryImages,
                    p.TourPanoramaUrl,
                    p.TourPanoramaAlt,
                    p.PropertyStatus,
                    p.CreatedAt,
                    ReviewCount = p.Reviews.Count(),
                    AverageRating = p.Reviews.Any()
                        ? Math.Round(p.Reviews.Average(r => (double)r.Rating), 1)
                        : 0.0,
                    IsFavorite = userId.HasValue && p.Favorites.Any(f => f.UserId == userId.Value),
                    HasPendingAppointment = userId.HasValue && p.Appointments.Any(a =>
                        a.ClientId == userId.Value && a.AppointmentStatus == AppointmentStatus.Pending),
                    HasConfirmedAppointment = userId.HasValue && p.Appointments.Any(a =>
                        a.ClientId == userId.Value && a.AppointmentStatus == AppointmentStatus.Confirmed)
                })
                .FirstOrDefaultAsync();

            if (property == null)
                return null;

            return new PropertyDetailsResponse(
                property.PropertyId,
                property.Title,
                property.Description,
                property.City,
                property.Neighborhood,
                property.MonthlyPrice,
                property.Bedrooms,
                property.AreaSqm,
                property.ImgUrl,
                property.GalleryImages,
                property.TourPanoramaUrl,
                property.TourPanoramaAlt,
                property.PropertyStatus,
                property.CreatedAt,
                property.AverageRating,
                property.ReviewCount,
                property.IsFavorite,
                property.HasPendingAppointment,
                property.HasConfirmedAppointment
            );
        }

        public async Task<List<PropertyResponse>> GetSimilarPropertiesAsync(Guid propertyId, int limit = 3)
        {
            var current = await _context.Properties
                .AsNoTracking()
                .Where(p => p.PropertyId == propertyId)
                .Select(p => new { p.City, p.Neighborhood })
                .FirstOrDefaultAsync();

            if (current == null)
                return new List<PropertyResponse>();

            return await _context.Properties
                .AsNoTracking()
                .Where(p => p.PropertyId != propertyId
                         && p.PropertyStatus == PropertyStatus.Available
                         && (p.Neighborhood == current.Neighborhood || p.City == current.City))
                .OrderByDescending(p => p.Neighborhood == current.Neighborhood)
                .ThenByDescending(p => p.CreatedAt)
                .Take(limit)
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
    }
}