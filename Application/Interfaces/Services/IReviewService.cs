using Application.Common;
using Application.DTOs.ReviewDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface IReviewService
{
    Task<PagedResult<GetReviewDto>> GetAllAsync();
    Task<PagedResult<GetReviewDto>> GetFilteredAsync(ReviewFilterDto filter);

    Task<Result<GetReviewDto?>> GetByIdAsync(int id);
    Task<Result<string>> CreateAsync(CreateReviewDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> UpdateAsync(int id, UpdateReviewDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole);
}