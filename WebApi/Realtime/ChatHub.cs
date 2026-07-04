using System.Security.Claims;
using Application.Interfaces.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace WebApi.Realtime;

[Authorize]
public class ChatHub(IGroupMemberRepository groupMemberRepository) : Hub
{
    public async Task JoinCourseGroup(int courseGroupId)
    {
        var userId = CurrentUserId;
        if (userId == null || !await groupMemberRepository.IsMemberAsync(courseGroupId, userId.Value))
            throw new HubException("You are not a member of this group");

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupKey(courseGroupId));
    }

    public async Task LeaveCourseGroup(int courseGroupId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupKey(courseGroupId));
    }

    private int? CurrentUserId
    {
        get
        {
            var claim = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }
    }

    public static string GroupKey(int courseGroupId) => $"course-group-{courseGroupId}";
}
