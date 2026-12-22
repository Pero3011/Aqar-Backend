using System.ComponentModel.DataAnnotations;
using Aqar.API.Enums;

namespace Aqar.API.DTOs;

public record InventoryPropResponse(
    Guid PropertyId,
    string Title,
    string City,
    string Neighborhood,
    decimal MonthlyPrice,
    int Bedrooms,
    double AreaSqm,
    string ImgUrl,
    PropertyStatus PropertyStatus,
    DateTime CreatedAt
);

public record UpdatePropStateRequest(
    [Required] Guid PropertyId,
    [Required] PropertyStatus PropertyStatus
);

public record InventoryResult(
    bool IsSuccess,
    string? ErrorMessage = null
)
{
    public static InventoryResult Success() => new(true);
    public static InventoryResult Failure(string message) => new(false, message);
}