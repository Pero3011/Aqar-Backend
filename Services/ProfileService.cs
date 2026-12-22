using Aqar.API.Data;
using Aqar.API.DTOs;

namespace Aqar.API.Services;

public class ProfileService : IProfileService
{
    private readonly AqarDbContext _dbContext;

    public ProfileService(AqarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public UserProfileDto? GetProfile(Guid userId)
    {
        var user = _dbContext.Users.FirstOrDefault(u => u.UserId == userId);

        if (user == null)
            return null;

        return new UserProfileDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.ToString(),
            CreatedAt = user.CreatedAt
        };
    }

    // بترجع null لو الإيميل مستخدم عند حد تاني أو اليوزر مش موجود
    public UserProfileDto? UpdateProfile(Guid userId, UpdateProfileDto model)
    {
        var user = _dbContext.Users.FirstOrDefault(u => u.UserId == userId);

        if (user == null)
            return null;

        var other = _dbContext.Users.FirstOrDefault(
            u => u.Email == model.Email && u.UserId != userId);

        if (other != null)
            return null;

        user.FullName = model.FullName;
        user.Email = model.Email;
        _dbContext.SaveChanges();

        return GetProfile(userId);
    }
}

