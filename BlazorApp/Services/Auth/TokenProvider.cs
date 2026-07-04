namespace BlazorApp.Services.Auth;

/// <summary>
/// Holds the current circuit's JWT access/refresh tokens in memory for the lifetime of the
/// SignalR circuit. Hydrated once at circuit start from the auth cookie's claims (see
/// DashboardLayout.OnInitializedAsync) - Blazor Server interactive components cannot reliably
/// read HttpContext/cookies directly once a circuit is running, so the tokens are copied into
/// this scoped service up front and refreshed in-memory afterwards.
/// </summary>
public class TokenProvider
{
    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public bool IsHydrated { get; private set; }

    public void Hydrate(string? accessToken, string? refreshToken)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        IsHydrated = true;
    }

    public void UpdateTokens(string accessToken, string refreshToken)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
    }
}
