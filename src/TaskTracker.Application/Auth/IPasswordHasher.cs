namespace TaskTracker.Application.Auth;

public interface IPasswordHasher
{
    /// <returns>A self-describing hash string (algorithm, parameters, salt, hash).</returns>
    string Hash(string password);

    /// <param name="passwordHash">
    /// The stored hash, or null when there is no such user: the implementation
    /// then does the same amount of work and returns false, so response time
    /// does not reveal which emails are registered.
    /// </param>
    bool Verify(string password, string? passwordHash);
}
