using Aqar.API.Enums;

namespace Aqar.API.DTOs;

public record VReqResponse(
    Guid AppointmentId,
    // client
    Guid ClientId,
    string ClientName,
    string ClientEmail,
    // property
    Guid PropertyId,
    string PropertyTitle,
    string City,
    string Neighborhood,
    decimal MonthlyPrice,
    string ImgUrl,
    // slot / notes
    DateOnly PreferredDate,
    string? TimeSlot,
    string? Notes,
    // status
    AppointmentStatus AppointmentStatus,
    DateTime CreatedAt
);

public class VReqFilter
{
    // "Pending", "Confirmed", "Cancelled" (or null/empty = all)
    public string? Status { get; set; }

    // searches client name, client email, property title, neighborhood
    public string? Search { get; set; }

    public string? City { get; set; }

    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }

    // "slot_earliest" (default), "slot_latest", "newest"
    public string? Sort { get; set; } = "slot_earliest";
}