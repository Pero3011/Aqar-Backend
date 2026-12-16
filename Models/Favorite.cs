using System.ComponentModel.DataAnnotations;

namespace Aqar.API.Models;

public class Favorite
{
    [Key]
    public Guid FavoriteId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    [Required]
    public Guid PropertyId { get; set; }

    public DateTime SavedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User User { get; set; } = null!;

    public Property Property { get; set; } = null!;
}