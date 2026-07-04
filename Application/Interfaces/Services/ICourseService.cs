using Application.Common;
using Application.DTOs.CourseDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface ICourseService
{
    Task<PagedResult<GetCourseDto>> GetAllAsync();
    Task<PagedResult<GetCourseDto>> GetFilteredAsync(CourseFilterDto filter);

    Task<Result<GetCourseDto?>> GetByIdAsync(int id);
    Task<Result<string>> CreateAsync(CreateCourseDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> UpdateAsync(int id, UpdateCourseDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> SetPublishedAsync(int id, bool isPublished, int currentUserId, string currentUserRole);
    Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole);
}