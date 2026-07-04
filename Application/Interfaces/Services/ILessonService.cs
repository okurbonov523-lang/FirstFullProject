using Application.Common;
using Application.DTOs.LessonDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface ILessonService
{
    Task<PagedResult<GetLessonDto>> GetAllAsync();
    Task<PagedResult<GetLessonDto>> GetFilteredAsync(LessonFilterDto filter);

    Task<Result<GetLessonDto?>> GetByIdAsync(int id);
    Task<Result<string>> CreateAsync(CreateLessonDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> UpdateAsync(int id, UpdateLessonDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole);
}