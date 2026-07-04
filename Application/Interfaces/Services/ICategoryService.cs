using Application.Common;
using Application.DTOs.CategoryDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface ICategoryService
{
    Task<PagedResult<GetCategoryDto>> GetAllAsync();
    Task<PagedResult<GetCategoryDto>> GetFilteredAsync(CategoryFilterDto filter);

    Task<Result<GetCategoryDto?>> GetByIdAsync(int id);
    Task<Result<string>> CreateAsync(CreateCategoryDto dto);
    Task<Result<string>> UpdateAsync(int id, UpdateCategoryDto dto);
    Task<Result<string>> DeleteAsync(int id);
}