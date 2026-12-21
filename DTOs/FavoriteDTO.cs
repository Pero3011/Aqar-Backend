namespace Aqar.API.DTOs
{
    public record FavoriteResponse(
        Guid PropertyId,
        string Title,
        string City,
        decimal MonthlyPrice,
        int Bedrooms,
        DateTime SavedAt
    );
}
