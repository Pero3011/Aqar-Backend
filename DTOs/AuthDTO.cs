using System.ComponentModel.DataAnnotations;

namespace Aqar.API.DTOs
{
    public record RegisterRequest(
        [Required, MaxLength(100)] string FullName,
        [Required, MaxLength(256), RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Invalid email format.")] string Email,
        [Required, MinLength(8)] string Password
    );

    public record LoginRequest(
        [Required, EmailAddress] string Email,
        [Required] string Password
    );

    public record AuthResponse(
        Guid UserId,
        string FullName,
        string Email,
        string Role
    );

    public enum AuthErrorType
    {
        Conflict,
        Unauthorized
    }

    public record AuthResult(
    bool IsSuccess,
    AuthResponse? Data = null,
    string? Token = null,
    string? ErrorMessage = null,
    AuthErrorType? ErrorType = null
)
    {
        public static AuthResult Success(AuthResponse data, string token) =>
            new(true, Data: data, Token: token);

        public static AuthResult Failure(string message, AuthErrorType type) =>
            new(false, ErrorMessage: message, ErrorType: type);
    }
}