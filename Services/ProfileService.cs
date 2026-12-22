using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services;

public class ProfileService : IProfileService
{
    private readonly AqarDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;

    public ProfileService(
        AqarDbContext dbContext,
        IPasswordHasher<User> passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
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
            PhoneNumber = user.PhoneNumber,
            Location = user.Location,
            PreferredContactMethod = user.PreferredContactMethod ?? "Email Only",
            Role = user.Role.ToString(),
            CreatedAt = user.CreatedAt
        };
    }

    // Returns null when the user doesn't exist or the email is already used by someone else.
    public UserProfileDto? UpdateProfile(Guid userId, UpdateProfileDto model)
    {
        var user = _dbContext.Users.FirstOrDefault(u => u.UserId == userId);

        if (user == null)
            return null;

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();

        var other = _dbContext.Users.FirstOrDefault(
            u => u.Email == normalizedEmail && u.UserId != userId);

        if (other != null)
            return null;

        user.FullName = model.FullName.Trim();
        user.Email = normalizedEmail;
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
        user.Location = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim();
        user.PreferredContactMethod = string.IsNullOrWhiteSpace(model.PreferredContactMethod)
            ? "Email Only"
            : model.PreferredContactMethod.Trim();
        _dbContext.SaveChanges();

        return GetProfile(userId);
    }

    public async Task<(bool Succeeded, string? Error)> ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null)
            return (false, "User not found.");

        var verification = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.CurrentPassword);

        if (verification == PasswordVerificationResult.Failed)
            return (false, "Current password is incorrect.");

        if (request.NewPassword != request.ConfirmPassword)
            return (false, "New password and confirmation do not match.");

        if (request.NewPassword.Length < 8 ||
            !request.NewPassword.Any(char.IsUpper) ||
            !request.NewPassword.Any(char.IsLower) ||
            !request.NewPassword.Any(char.IsDigit))
        {
            return (false, "New password must be at least 8 characters and include uppercase, lowercase, and a number.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        await _dbContext.SaveChangesAsync();

        return (true, null);
    }
}
