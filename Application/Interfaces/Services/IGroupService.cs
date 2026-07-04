using Application.Common;
using Application.DTOs.GroupDto;
using Application.DTOs.StudentDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface IGroupService
{
    Task<PagedResult<GetGroupDto>> GetFilteredAsync(GroupFilterDto filter);
    Task<PagedResult<GetGroupDto>> GetMyAsync(int currentUserId, string currentUserRole, GroupFilterDto filter);

    Task<Result<GetGroupDto?>> GetByIdAsync(int id, int currentUserId, string currentUserRole);
    Task<Result<List<GetStudentDto>>> GetStudentsAsync(int groupId, int currentUserId, string currentUserRole);

    Task<Result<string>> CreateAsync(CreateGroupDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> UpdateAsync(int id, UpdateGroupDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole);

    Task<Result<string>> AddStudentAsync(int groupId, int studentId, int currentUserId, string currentUserRole);
    Task<Result<string>> RemoveStudentAsync(int groupId, int studentId, int currentUserId, string currentUserRole);
}
