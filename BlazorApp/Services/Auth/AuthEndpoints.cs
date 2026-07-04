using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Application.DTOs.PasswordsDto;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BlazorApp.Services.Auth;

public static class AuthEndpoints
{
    public const string AccessTokenClaimType = "access_token";
    public const string RefreshTokenClaimType = "refresh_token";

    /// <summary>
    /// Plain (non-Blazor) HTTP endpoints for sign-in/sign-out. Login needs to run outside the
    /// Blazor render pipeline because it must call HttpContext.SignInAsync to write the auth
    /// cookie - something an interactive Razor component cannot do once the SignalR circuit is
    /// up (there's no live per-request HttpContext to set a Set-Cookie header on).
    /// </summary>
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/account/login", async (HttpContext http, IHttpClientFactory httpClientFactory) =>
        {
            var form = await http.Request.ReadFormAsync();
            var email = form["email"].ToString();
            var password = form["password"].ToString();
            var returnUrl = form["returnUrl"].ToString();

            var client = httpClientFactory.CreateClient("ApiRaw");
            var response = await client.PostAsJsonAsync("api/auth/login", new LoginDto { Email = email, Password = password });

            if (!response.IsSuccessStatusCode)
                return RedirectToLogin(returnUrl, "invalid");

            var result = await response.Content.ReadFromJsonAsync<LoginResultDto>();
            if (result is not { IsSuccess: true, Data: not null })
                return RedirectToLogin(returnUrl, "invalid");

            var principal = BuildPrincipal(result.Data);
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            });

            if (!string.IsNullOrWhiteSpace(returnUrl) && returnUrl.StartsWith('/'))
                return Results.Redirect(returnUrl);

            // "/" (Dashboard) is Admin-only - send Instructor/Student straight to a page their
            // role can actually use instead of round-tripping through Routes.razor's NotAuthorized.
            var role = principal.FindFirst("role")?.Value;
            return Results.Redirect(FallbackPathForRole(role));
        });

        app.MapPost("/account/logout", async (HttpContext http, IHttpClientFactory httpClientFactory) =>
        {
            var refreshToken = http.User.FindFirst(RefreshTokenClaimType)?.Value;

            if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                var client = httpClientFactory.CreateClient("ApiRaw");
                try
                {
                    await client.PostAsJsonAsync("api/auth/logout", new RefreshTokenRequestDto { RefreshToken = refreshToken });
                }
                catch
                {
                    // best-effort revoke - still sign the local cookie out even if the API call fails
                }
            }

            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/login");
        });

        // Cookie middleware's AccessDeniedPath: hit on the very first HTTP request (before any
        // Blazor circuit/router exists) when an authenticated user's role fails an
        // [Authorize(Roles=...)] check on a page - e.g. a Student typing /students into the
        // address bar. Must NOT point back at /login (that would show an already-logged-in user
        // a login form, and re-submitting would just bounce them right back here in a loop).
        app.MapGet("/account/access-denied", (HttpContext http) =>
        {
            var role = http.User.FindFirst("role")?.Value;
            return Results.Redirect(FallbackPathForRole(role));
        });
    }

    /// <summary>Where to send a signed-in user whose role can't use the page they hit.</summary>
    public static string FallbackPathForRole(string? role) => role switch
    {
        "Instructor" => "/courses",
        "Student" => "/my-courses",
        _ => "/"
    };

    private static IResult RedirectToLogin(string returnUrl, string error)
    {
        var url = $"/login?error={error}" + (string.IsNullOrWhiteSpace(returnUrl) ? "" : $"&returnUrl={Uri.EscapeDataString(returnUrl)}");
        return Results.Redirect(url);
    }

    private static ClaimsPrincipal BuildPrincipal(UserInfoDto userInfo)
    {
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(userInfo.AccessToken);

        // The API's JwtTokenService issues claims via ClaimTypes.Name/ClaimTypes.Role, but
        // JwtSecurityTokenHandler's default outbound map shortens them to "unique_name"/"role" in
        // the actual token. ReadJwtToken (unlike ValidateToken) does no inbound remapping, so the
        // parsed claims literally have Type == "unique_name"/"role" - roleType must match that
        // exact string or every IsInRole()/[Authorize(Roles=...)] check silently fails.
        var identity = new ClaimsIdentity(jwt.Claims, CookieAuthenticationDefaults.AuthenticationScheme,
            nameType: JwtRegisteredClaimNames.UniqueName, roleType: "role");

        identity.AddClaim(new Claim(AccessTokenClaimType, userInfo.AccessToken));
        identity.AddClaim(new Claim(RefreshTokenClaimType, userInfo.RefreshToken));

        return new ClaimsPrincipal(identity);
    }

    // Application.Results.Result<T> has private constructors (only Ok/Fail factory methods), so
    // System.Text.Json can't materialize it directly - mirror its JSON shape locally instead.
    private class LoginResultDto
    {
        public bool IsSuccess { get; set; }
        public UserInfoDto? Data { get; set; }
        public string? Error { get; set; }
    }
}
