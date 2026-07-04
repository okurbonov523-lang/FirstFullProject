using Application.DTOs.ChatDto;
using Application.DTOs.MentorMessageDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.SignalR;

namespace WebApi.Realtime;

public class SignalRChatNotifier(IHubContext<ChatHub> hubContext) : IChatNotifier
{
    public Task NotifyGroupMessageAsync(int courseGroupId, GetGroupMessageDto message)
        => hubContext.Clients.Group(ChatHub.GroupKey(courseGroupId)).SendAsync("ReceiveGroupMessage", message);

    public Task NotifyMentorMessageAsync(int receiverUserId, GetMentorMessageDto message)
        => hubContext.Clients.User(receiverUserId.ToString()).SendAsync("ReceiveMentorMessage", message);
}
