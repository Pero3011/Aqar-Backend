using System.ComponentModel.DataAnnotations;
using Aqar.API.Enums;

namespace Aqar.API.DTOs
{
    public record AddPropertyRequest
    (
        [Required, MaxLength(150)] string Title,
        [Required] string Description,
        [Required, MaxLength(100)] string City,
        [Required, MaxLength(100)] string Neighborhood,
        [Required] decimal MonthlyPrice,
        [Required] int Bedrooms,
        [Required, Range(0.1,double.MaxValue,ErrorMessage = "AreaSqm must be greater than 0.")] double AreaSqm,
        [Required] string ImgUrl,
        [Required, EnumDataType(typeof(PropertyStatus))] PropertyStatus PropertyStatus,
        List<string>? GalleryImages = null,
        string? TourPanoramaUrl = null,
        string? TourPanoramaAlt = null
    );

    public record PropertyResponse(
        [Required] Guid PropertyId,
        [Required, MaxLength(150)] string Title,
        [Required] string Description,
        [Required, MaxLength(100)] string City,
        [Required, MaxLength(100)] string Neighborhood,
        [Required] decimal MonthlyPrice,
        [Required] int Bedrooms,
        [Required, Range(0.1, double.MaxValue, ErrorMessage = "AreaSqm must be greater than 0.")] double AreaSqm,
        [Required] string ImgUrl,
        PropertyStatus PropertyStatus,
        DateTime CreatedAt
    );

    public record PropertyDetailsResponse(
        Guid PropertyId,
        string Title,
        string Description,
        string City,
        string Neighborhood,
        decimal MonthlyPrice,
        int Bedrooms,
        double AreaSqm,
        string ImgUrl,
        List<string> GalleryImages,
        string? TourPanoramaUrl,
        string? TourPanoramaAlt,
        PropertyStatus PropertyStatus,
        DateTime CreatedAt,
        double AverageRating,
        int ReviewCount,
        bool IsFavorite,
        bool HasPendingAppointment,
        bool HasConfirmedAppointment
    );

    public enum PropertyErrorType
    {
        Conflict,
        Unauthorized,
        Not_Found,
        BadRequest
    }

    public record PropertyResult(
        bool IsSuccess,
        PropertyResponse? Data = null,
        string? Token = null,
        string? ErrorMessage = null,
        PropertyErrorType? ErrorType = null
        )
    {
        public static PropertyResult Success(PropertyResponse data) =>
            new(true, Data: data);

        public static PropertyResult Failure(string message, PropertyErrorType type) =>
            new(false, ErrorMessage: message, ErrorType: type);

        // What the website can ask for. Everything is optional.
        public class PropertyFilter
        {
            public string? City { get; set; }
            public decimal? MinPrice { get; set; }
            public decimal? MaxPrice { get; set; }
            public int? Bedrooms { get; set; }
            public string? Sort { get; set; }
        }
    }
}