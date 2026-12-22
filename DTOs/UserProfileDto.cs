namespace Aqar.API.DTOs;

// البيانات اللي بترجع للفرونت (من غير PasswordHash)
public class UserProfileDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

