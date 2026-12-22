using System.ComponentModel.DataAnnotations;

namespace Aqar.API.DTOs
{
    // What the client sends from the "Request Viewing" form
    public record BookAppointmentRequest(
        Guid PropertyId,
        DateOnly PreferredDate,
        string? TimeSlot,
        string? Notes
    );

    // The 4 cards at the top of the page
    public record AppointmentStats(
        int TotalAppointments,
        int PendingAppointments,
        int ConfirmedAppointments,
        int CancelledAppointments
    );

    // What the list can ask for: /api/appointments/mine?status=Pending&page=2
    public class AppointmentFilterRequest
    {
        public string SearchString { get; set; } = string.Empty;
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string? Status { get; set; }

        // "upcoming" = nearest date first, "oldest" = the opposite
        public string Sort { get; set; } = "upcoming";

        [Range(1, 100000)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 6;
    }

    // One appointment card
    public record AppointmentResponse(
        Guid Id,
        string Status,
        DateOnly PreferredDate,
        string? TimeSlot,
        string? Notes,
        DateTime CreatedAt,
        Guid PropertyId,
        string PropertyTitle,
        string PropertyNeighborhood,
        string PropertyCity,
        decimal PropertyMonthlyPrice,
        string PropertyImgUrl
    );

    // What the client sends from "Edit Request Notes"
    public record UpdateNotesRequest(
        [MaxLength(500)] string? Notes
    );

    // Admin requests table row (client + property details for dispatching)
    public record AdminAppointmentResponse(
        Guid Id,
        string Status,
        DateOnly PreferredDate,
        string? TimeSlot,
        string? Notes,
        DateTime CreatedAt,
        Guid ClientId,
        string ClientName,
        string ClientEmail,
        string? ClientPhone,
        Guid PropertyId,
        string PropertyTitle,
        string PropertyNeighborhood,
        string PropertyCity,
        decimal PropertyMonthlyPrice,
        string PropertyImgUrl
    );

    // Admin status update (Pending -> Confirmed / Cancelled)
    public record UpdateAppointmentStatusRequest(
        [Required] string Status
    );

    // One page of cards, plus the total for "Showing 1 - 6 of 8"
    public record AppointmentsPage(
        List<AppointmentResponse> Items,
        int TotalCount,
        int Page,
        int PageSize
    );
}