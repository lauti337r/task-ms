using TaskTracker.Application.Auth;

namespace TaskTracker.Infrastructure.Security;

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    public const int Iterations = 600_000;

    public string Hash(string password) => throw new NotImplementedException();

    public bool Verify(string password, string passwordHash) => throw new NotImplementedException();
}
