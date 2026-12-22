using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services;

public interface IInvService
{
    Task<List<InventoryPropResponse>> GetAllProp();
    Task<InventoryResult> UpdatePropState(Guid propertyId, PropertyStatus newStatus);
}

public class InvService : IInvService
{
    private readonly AqarDbContext _context;

    public InvService(AqarDbContext context)
    {
        _context = context;
    }

    // 1) Get all properties to display in the inventory table
    public async Task<List<InventoryPropResponse>> GetAllProp()
    {
        var properties = await _context.Properties
            .AsNoTracking() // read-only query, so no tracking overhead
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new InventoryPropResponse(
                p.PropertyId,
                p.Title,
                p.City,
                p.Neighborhood,
                p.MonthlyPrice,
                p.Bedrooms,
                p.AreaSqm,
                p.ImgUrl,
                p.PropertyStatus,
                p.CreatedAt
            ))
            .ToListAsync();

        return properties;
    }

    public async Task<InventoryResult> UpdatePropState(Guid propertyId, PropertyStatus newStatus)
    {
        var property = await _context.Properties
            .FirstOrDefaultAsync(p => p.PropertyId == propertyId);

        if (property == null)
            return InventoryResult.Failure("Property not found.");

        // avoid an unnecessary DB write when status is unchanged
        if (property.PropertyStatus == newStatus)
            return InventoryResult.Success();

        property.PropertyStatus = newStatus;
        await _context.SaveChangesAsync();

        return InventoryResult.Success();
    }
}
