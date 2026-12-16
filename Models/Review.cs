using System.ComponentModel.DataAnnotations;

namespace Aqar.API.Models;

public class Review
{
    [Key]
    public Guid ReviewId { get; set; }

    [Required]
    public Guid ClientId { get; set; }

    [Required]
    public Guid PropertyId { get; set; }

    [Required]
    public int Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User Client { get; set; } = null!;

    public Property Property { get; set; } = null!;
}