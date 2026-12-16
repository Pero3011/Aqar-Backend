using System.ComponentModel.DataAnnotations;

namespace Aqar.API.Models;

public class Review
{
    [Key]
    public int ReviewId { get; set; }

    [Required]
    public int ClientId { get; set; }

    [Required]
    public int PropertyId { get; set; }

    [Required]
    public int Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User Client { get; set; } = null!;

    public Property Property { get; set; } = null!;
}