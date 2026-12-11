using System.Security.Claims;
using GreenGrid.Application.Common;
using GreenGrid.Domain.Enums;

namespace GreenGrid.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        if (!int.TryParse(raw, out var userId))
        {
            throw new ApiException("Invalid or missing user identity claim.", 401);
        }
        return userId;
    }

    public static string GetEmail(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.Email) ?? user.FindFirstValue("email") ?? "unknown@greengrid.solar";

    public static UserRole GetRole(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.Role);
        if (!Enum.TryParse<UserRole>(raw, out var role))
        {
            throw new ForbiddenAccessException("User role claim is missing or invalid.");
        }
        return role;
    }
}
