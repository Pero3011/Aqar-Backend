using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services
{
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(RegisterRequest request);
        Task<AuthResult> LoginAsync(LoginRequest request);
    }

    public class AuthService : IAuthService
    {
        private readonly AqarDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ITokenService _tokenService;

        public AuthService(
            AqarDbContext context,
            IPasswordHasher<User> passwordHasher,
            ITokenService tokenService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
        }


        public async Task<AuthResult> RegisterAsync(RegisterRequest request)
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();

            var emailExists = await _context.Users
                .AnyAsync(u => u.Email == normalizedEmail);

            if (emailExists)
            {
                return AuthResult.Failure("Email is already registered.", AuthErrorType.Conflict);
            }

            var user = new User
            {
                UserId = Guid.NewGuid(),
                FullName = request.FullName.Trim(),
                Email = normalizedEmail,
                PasswordHash = string.Empty
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var token = _tokenService.CreateToken(user);
            var response = new AuthResponse(user.UserId, user.FullName, user.Email, user.Role.ToString());

            return AuthResult.Success(response, token);
        }

        public async Task<AuthResult> LoginAsync(LoginRequest request)
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user is null)
            {
                return AuthResult.Failure("Invalid email or password.", AuthErrorType.Unauthorized);
            }

            var verificationResult = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password);

            if (verificationResult == PasswordVerificationResult.Failed)
            {
                return AuthResult.Failure("Invalid email or password.", AuthErrorType.Unauthorized);
            }

            // Re-hash automatically if ASP.NET Core upgrades its default PBKDF2 iteration count
            if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
                await _context.SaveChangesAsync();
            }

            var token = _tokenService.CreateToken(user);
            var response = new AuthResponse(user.UserId, user.FullName, user.Email, user.Role.ToString());

            return AuthResult.Success(response, token);
        }
    }
}