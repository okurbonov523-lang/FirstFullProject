using Application.DTOs.ChatDto;
using Application.Results;
using Microsoft.AspNetCore.Http;

namespace Application.Interfaces.Services;

public interface ICourseGroupService
{
    Task<List<GetCourseGroupDto>> GetMyGroupsAsync(int currentUserId);
    Task<Result<List<GetGroupMessageDto>>> GetMessagesAsync(int courseGroupId, int currentUserId, int page, int pageSize);
    Task<Result<GetGroupMessageDto>> SendMessageAsync(int courseGroupId, int currentUserId, SendGroupMessageDto dto, IFormFile? file);

    /// <summary>Called after a student enrolls: finds-or-creates the course's main and mentor
    /// groups and makes sure both the student and (for a newly created mentor group) the
    /// instructor are members.</summary>
    Task EnsureEnrollmentGroupsAsync(int courseId, int instructorId, int studentUserId);

    Task<Result<List<GetCourseGroupDto>>> GetByCourseAsync(int courseId, int currentUserId, string currentUserRole);
    Task<Result<string>> CreateGroupAsync(CreateCourseGroupDto dto, int currentUserId, string currentUserRole);
    Task<Result<List<GetGroupMemberDto>>> GetMembersAsync(int courseGroupId, int currentUserId, string currentUserRole);
    Task<Result<string>> AddMemberAsync(int courseGroupId, int userId, int currentUserId, string currentUserRole);
    Task<Result<string>> RemoveMemberAsync(int courseGroupId, int userId, int currentUserId, string currentUserRole);
}
