using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.DTOs.PasswordsDto;
using Microsoft.AspNetCore.Components.Authorization;

namespace BlazorApp.Services.Auth;

/// <summary>
/// Attaches the current access token to every outgoing API request and transparently
/// refreshes it once on a 401 before giving up.
///
/// The token is lazily resolved from the cascaded AuthenticationState (populated from the auth
/// cookie's claims) rather than requiring some other component to have already called
/// TokenProvider.Hydrate() first - components render concurrently with their layout's own
/// OnInitializedAsync, so a page's first API call can otherwise race ahead of that hydration and
/// go out unauthenticated.
/// </summary>
public class AuthorizedHttpMessageHandler(
    TokenProvider tokenProvider,
    AuthenticationStateProvider authStateProvider,
    IHttpClientFactory httpClientFactory) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await EnsureHydratedAsync();
        ApplyToken(request);

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode != HttpStatusCode.Unauthorized || string.IsNullOrWhiteSpace(tokenProvider.RefreshToken))
            return response;

        response.Dispose();

        if (!await TryRefreshAsync(cancellationToken))
            return await base.SendAsync(CloneRequest(request), cancellationToken);

        ApplyToken(request);
        return await base.SendAsync(CloneRequest(request), cancellationToken);
    }

    private async Task EnsureHydratedAsync()
    {
        if (tokenProvider.IsHydrated)
            return;

        var state = await authStateProvider.GetAuthenticationStateAsync();
        var accessToken = state.User.FindFirst(AuthEndpoints.AccessTokenClaimType)?.Value;
        var refreshToken = state.User.FindFirst(AuthEndpoints.RefreshTokenClaimType)?.Value;
        tokenProvider.Hydrate(accessToken, refreshToken);
    }

    private void ApplyToken(HttpRequestMessage request)
    {
        if (!string.IsNullOrWhiteSpace(tokenProvider.AccessToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenProvider.AccessToken);
    }

    private async Task<bool> TryRefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            var rawClient = httpClientFactory.CreateClient("ApiRaw");
            var response = await rawClient.PostAsJsonAsync("api/auth/refresh",
                new RefreshTokenRequestDto { RefreshToken = tokenProvider.RefreshToken! }, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return false;

            var result = await response.Content.ReadFromJsonAsync<RefreshResultDto>(cancellationToken: cancellationToken);
            if (result is not { IsSuccess: true, Data: not null })
                return false;

            tokenProvider.UpdateTokens(result.Data.AccessToken, result.Data.RefreshToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Application.Results.Result<T> has private constructors (only Ok/Fail factory methods), so
    // System.Text.Json can't materialize it directly - mirror its JSON shape locally instead.
    private class RefreshResultDto
    {
        public bool IsSuccess { get; set; }
        public UserInfoDto? Data { get; set; }
    }

    private static HttpRequestMessage CloneRequest(HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Content = request.Content,
            Version = request.Version
        };

        foreach (var header in request.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        return clone;
    }
}
