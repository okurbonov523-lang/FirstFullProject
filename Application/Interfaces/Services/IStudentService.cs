using Application.Common;
using Application.DTOs.StudentDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface IStudentService
{
    Task<PagedResult<GetStudentDto>> GetAllAsync();
    Task<PagedResult<GetStudentDto>> GetFilteredAsync(StudentFilterDto filter);

    Task<Result<GetStudentDto?>> GetByIdAsync(int id);
    Task<Result<string>> CreateAsync(CreateStudentDto dto);
    Task<Result<string>> UpdateAsync(int id, UpdateStudentDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> DeleteAsync(int id);
}