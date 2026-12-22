using Aqar.API.DTOs;

namespace Aqar.API.Services;

public interface IProfileService
{
    UserProfileDto? GetProfile(Guid userId);
    UserProfileDto? UpdateProfile(Guid userId, UpdateProfileDto model);
    Task<(bool Succeeded, string? Error)> ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
}
