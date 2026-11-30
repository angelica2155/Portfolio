using System.Security.Claims;

namespace portfolio.Services;

// Small helpers to read "who is signed in" from the login cookie.
public static class UserExtensions
{
    // null = nobody is signed in
    public static long? GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(value, out var id) ? id : null;
    }

    // For pages that are already protected by [Authorize]
    public static long RequireUserId(this ClaimsPrincipal user) =>
        user.GetUserId() ?? throw new UnauthorizedAccessException();
}
 