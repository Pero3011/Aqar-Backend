using System.ComponentModel.DataAnnotations;

namespace Aqar.API.DTOs;

public class UpdateProfileDto
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = "";

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = "";

    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [MaxLength(120)]
    public string? Location { get; set; }

    [MaxLength(30)]
    public string? PreferredContactMethod { get; set; }
}

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required] string NewPassword,
    [Required] string ConfirmPassword
);
