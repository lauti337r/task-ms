using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace TaskTracker.Infrastructure.Hosting;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The authenticated user's id from the JWT "sub" claim. Only call this
    /// behind [Authorize]; a validated token always carries it.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : throw new InvalidOperationException("Authenticated principal has no valid 'sub' claim.");
}
