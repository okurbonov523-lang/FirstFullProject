using Application.DTOs.ChatDto;
using Application.DTOs.MentorMessageDto;

namespace Application.Interfaces.Services;

/// <summary>
/// Abstraction over the realtime transport (SignalR) so Application services can push chat
/// events without depending on WebApi/Infrastructure, where the actual hub lives.
/// </summary>
public interface IChatNotifier
{
    Task NotifyGroupMessageAsync(int courseGroupId, GetGroupMessageDto message);
    Task NotifyMentorMessageAsync(int receiverUserId, GetMentorMessageDto message);
}
