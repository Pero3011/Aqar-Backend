using System.ComponentModel.DataAnnotations;
using Aqar.API.Enums;

namespace Aqar.API.Models;

public class Property
{
    [Key]
    public Guid PropertyId { get; set; }

    [Required]
    public required string Title { get; set; }

    [Required]
    public required string Description { get; set; }

    [Required]
    public required string City { get; set; }

    [Required]
    public required string Neighborhood { get; set; }

    [Required]
    public decimal MonthlyPrice { get; set; }

    [Required]
    public int Bedrooms { get; set; }

    [Required]
    public double AreaSqm { get; set; }

    [Required]
    public required string ImgUrl { get; set; }

    public List<string> GalleryImages { get; set; } = new();

    public string? TourPanoramaUrl { get; set; }

    public string? TourPanoramaAlt { get; set; }

    [Required]
    public PropertyStatus PropertyStatus { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Review> Reviews { get; set; }
        = new List<Review>();

    public ICollection<ViewingAppointment> Appointments { get; set; }
        = new List<ViewingAppointment>();

    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
}