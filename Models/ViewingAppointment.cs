using System.ComponentModel.DataAnnotations;
using Aqar.API.Enums;


namespace Aqar.API.Models;

public class ViewingAppointment
{
    [Key]
    public int AppointmentId { get; set; }

    [Required]
    public int ClientId { get; set; }

    [Required]
    public int PropertyId { get; set; }

    [Required]
    public DateOnly PreferredDate { get; set; }

    public string? TimeSlot { get; set; }

    public string? Notes { get; set; }

    [Required]
    public AppointmentStatus AppointmentStatus { get; set; }
        = AppointmentStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User Client { get; set; } = null!;

    public Property Property { get; set; } = null!;
}