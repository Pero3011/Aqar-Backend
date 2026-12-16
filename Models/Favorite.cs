using System.ComponentModel.DataAnnotations;

namespace Aqar.API.Models;

public class Favorite
{
    [Key]
    public int FavoriteId { get; set; }

    [Required]
    public int UserId { get; set; }

    [Required]
    public int PropertyId { get; set; }

    public DateTime SavedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User User { get; set; } = null!;

    public Property Property { get; set; } = null!;
}