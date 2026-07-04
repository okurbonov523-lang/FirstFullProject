using Application.Common;
using Application.DTOs.EnrollmentDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface IEnrollmentService
{
    Task<PagedResult<GetEnrollmentDto>> GetAllAsync();
    Task<PagedResult<GetEnrollmentDto>> GetFilteredAsync(EnrollmentFilterDto filter);
    Task<PagedResult<GetEnrollmentDto>> GetMyAsync(int currentUserId, EnrollmentFilterDto filter);

    Task<Result<GetEnrollmentDto?>> GetByIdAsync(int id);
    Task<Result<string>> CreateAsync(CreateEnrollmentDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> UpdateAsync(int id, UpdateEnrollmentDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> DeleteAsync(int id);
}