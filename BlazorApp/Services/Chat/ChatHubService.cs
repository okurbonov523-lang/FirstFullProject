using Application.DTOs.ChatDto;
using Application.DTOs.MentorMessageDto;
using BlazorApp.Services.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.SignalR.Client;

namespace BlazorApp.Services.Chat;

/// <summary>
/// One HubConnection per circuit, shared by the Chats/Chat pages. Mirrors
/// AuthorizedHttpMessageHandler's token-hydration approach (see that class for why) so the
/// realtime connection authenticates with the same JWT used for REST calls.
/// </summary>
public class ChatHubService(
    TokenProvider tokenProvider,
    AuthenticationStateProvider authStateProvider,
    IConfiguration configuration) : IAsyncDisposable
{
    private HubConnection? _connection;

    public event Action<GetGroupMessageDto>? GroupMessageReceived;
    public event Action<GetMentorMessageDto>? MentorMessageReceived;

    public async Task<HubConnection> EnsureConnectedAsync()
    {
        if (_connection == null)
        {
            if (!tokenProvider.IsHydrated)
            {
                var state = await authStateProvider.GetAuthenticationStateAsync();
                var accessToken = state.User.FindFirst(AuthEndpoints.AccessTokenClaimType)?.Value;
                var refreshToken = state.User.FindFirst(AuthEndpoints.RefreshTokenClaimType)?.Value;
                tokenProvider.Hydrate(accessToken, refreshToken);
            }

            var baseUrl = configuration["Api:BaseUrl"]!.TrimEnd('/');

            _connection = new HubConnectionBuilder()
                .WithUrl($"{baseUrl}/hubs/chat", options =>
                {
                    options.AccessTokenProvider = () => Task.FromResult(tokenProvider.AccessToken);
                })
                .WithAutomaticReconnect()
                .Build();

            _connection.On<GetGroupMessageDto>("ReceiveGroupMessage", msg => GroupMessageReceived?.Invoke(msg));
            _connection.On<GetMentorMessageDto>("ReceiveMentorMessage", msg => MentorMessageReceived?.Invoke(msg));
        }

        if (_connection.State == HubConnectionState.Disconnected)
            await _connection.StartAsync();

        return _connection;
    }

    public async Task JoinCourseGroupAsync(int courseGroupId)
    {
        var connection = await EnsureConnectedAsync();
        await connection.InvokeAsync("JoinCourseGroup", courseGroupId);
    }

    public async Task LeaveCourseGroupAsync(int courseGroupId)
    {
        if (_connection is { State: HubConnectionState.Connected })
            await _connection.InvokeAsync("LeaveCourseGroup", courseGroupId);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection != null)
            await _connection.DisposeAsync();
    }
}
