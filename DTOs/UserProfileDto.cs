namespace Aqar.API.DTOs;

// ???????? ???? ????? ??????? (?? ??? PasswordHash)
public class UserProfileDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public string? Location { get; set; }
    public string? PreferredContactMethod { get; set; }
    public string Role { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
