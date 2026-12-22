using System.ComponentModel.DataAnnotations;
using Aqar.API.Enums;

namespace Aqar.API.Models;

public class User
{
    [Key]
    public Guid UserId { get; set; }

    [Required]
    public required string FullName { get; set; }

    [Required]
    public required string Email { get; set; }

    [Required]
    public required string PasswordHash { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Location { get; set; }

    public string? PreferredContactMethod { get; set; } = "Email Only";

    [Required]
    public UserRole Role { get; set; } = UserRole.Client;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    public ICollection<ViewingAppointment> ViewingAppointments { get; set; } = new List<ViewingAppointment>();
}