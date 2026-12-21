namespace Aqar.API.DTOs
{
    // What we send back for each property
    public record PropertyResponse(
        Guid PropertyId,
        string Title,
        string City,
        string Neighborhood,
        decimal MonthlyPrice,
        int Bedrooms,
        double AreaSqm,
        string ImgUrl,
        DateTime CreatedAt
    );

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