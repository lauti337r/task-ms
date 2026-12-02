namespace TaskTracker.Domain.Users;

/// <summary>A registered user. Email is stored normalised (trimmed, lowercase).</summary>
public sealed record User(Guid Id, string Email, string PasswordHash, DateTimeOffset CreatedAt);
