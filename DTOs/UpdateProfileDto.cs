namespace Aqar.API.DTOs;

// البيانات الوحيدة اللي اليوزر يقدر يعدلها
public class UpdateProfileDto
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
}
