namespace TaskTracker.Application.Auth;

public interface IPasswordHasher
{
    /// <returns>A self-describing hash string (algorithm, parameters, salt, hash).</returns>
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}
