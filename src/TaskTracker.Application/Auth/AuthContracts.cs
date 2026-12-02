using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Auth;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Email is required.")]
    public string? Email { get; init; }

    [Required(ErrorMessage = "Password is required.")]
    public string? Password { get; init; }
}

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Email is required.")]
    public string? Email { get; init; }

    [Required(ErrorMessage = "Password is required.")]
    public string? Password { get; init; }
}

public sealed record UserResponse(Guid Id, string Email, DateTimeOffset CreatedAt);

public sealed record TokenResponse(string Token, DateTimeOffset ExpiresAt);
