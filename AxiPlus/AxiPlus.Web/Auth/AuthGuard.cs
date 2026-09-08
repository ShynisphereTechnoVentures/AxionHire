using AxiPlus.Web.Services;

namespace AxiPlus.Web.Auth;

public static class AuthGuard
{
    /// <summary>
    /// Determines whether is authenticated for AuthGuard.
    /// </summary>
    public static async Task<bool> IsAuthenticated(
        AuthService authService)
    {
        var token = await authService.GetTokenAsync();

        return !string.IsNullOrEmpty(token);
    }
}