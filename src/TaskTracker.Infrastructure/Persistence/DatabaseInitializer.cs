using Microsoft.Extensions.Logging;
using TaskTracker.Application.Auth;

namespace TaskTracker.Infrastructure.Persistence;

#pragma warning disable CS9113 // Stub: parameters are used once implemented.
public sealed class DatabaseInitializer(DatabaseOptions options, IPasswordHasher hasher, TimeProvider clock, ILogger<DatabaseInitializer> logger)
{
    public Task InitializeAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
