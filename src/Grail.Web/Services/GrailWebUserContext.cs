using System.Security.Claims;
using Grail.Core.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;

namespace Grail.Web.Services;

/// <summary>
/// Resolves the current authenticated Supabase user (or Guest fallback) across HTTP requests and InteractiveServer circuits.
/// </summary>
public sealed class GrailWebUserContext(
    IHttpContextAccessor httpContextAccessor,
    AuthenticationStateProvider? authStateProvider = null) : IGrailUserContext
{
    public async Task<GrailUserInfo> GetCurrentUserAsync(CancellationToken ct = default)
    {
        var httpPrincipal = httpContextAccessor.HttpContext?.User;
        if (httpPrincipal?.Identity?.IsAuthenticated == true)
        {
            return ExtractUser(httpPrincipal);
        }

        if (authStateProvider is not null)
        {
            try
            {
                var state = await authStateProvider.GetAuthenticationStateAsync();
                if (state.User.Identity?.IsAuthenticated == true)
                {
                    return ExtractUser(state.User);
                }
            }
            catch (InvalidOperationException)
            {
                // Outside an active Blazor circuit (e.g., background or non-UI scope)
            }
        }

        return GrailUserInfo.Guest;
    }

    private static GrailUserInfo ExtractUser(ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return GrailUserInfo.Guest;

        var email = principal.FindFirstValue(ClaimTypes.Email) ?? principal.Identity?.Name;
        return new GrailUserInfo(userId.Trim(), email, IsAuthenticated: true);
    }
}
