using Application.Common;
using Application.DTOs.CategoryDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public class CategoryService(
    ICategoryRepository categoryRepository,
    IMemoryCache cache,
    ILogger<CategoryService> logger) : ICategoryService
{
    private const string AllCategoriesCacheKey = "categories_all";

    public async Task<PagedResult<GetCategoryDto>> GetAllAsync()
    {
        if (cache.TryGetValue(AllCategoriesCacheKey, out PagedResult<GetCategoryDto>? cached))
            return cached!;

        var query = await categoryRepository.GetAllAsync();
        var totalCount = await query.CountAsync();

        var categories = await query
            .Select(c => new GetCategoryDto { Id = c.Id, Name = c.Name, Description = c.Description, Icon = c.Icon })
            .ToListAsync();

        var result = PagedResult<GetCategoryDto>.Ok(categories, totalCount, 1, totalCount);
        cache.Set(AllCategoriesCacheKey, result, TimeSpan.FromMinutes(10));

        return result;
    }

    public async Task<PagedResult<GetCategoryDto>> GetFilteredAsync(CategoryFilterDto filter)
    {
        var query = await categoryRepository.GetAllAsync();

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(term) ||
                                   (c.Description != null && c.Description.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync();

        var categories = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(c => new GetCategoryDto { Id = c.Id, Name = c.Name, Description = c.Description, Icon = c.Icon })
            .ToListAsync();

        return PagedResult<GetCategoryDto>.Ok(categories, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<Result<GetCategoryDto?>> GetByIdAsync(int id)
    {
        var category = await categoryRepository.GetByIdAsync(id);
        if (category == null)
            return Result<GetCategoryDto?>.Fail("Category not found", ErrorType.NotFound);

        return Result<GetCategoryDto?>.Ok(new GetCategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            Icon = category.Icon
        });
    }

    public async Task<Result<string>> CreateAsync(CreateCategoryDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return Result<string>.Fail("Name is required", ErrorType.Validation);

            if (dto.Icon?.Length > 50)
                return Result<string>.Fail("Icon max length is 50", ErrorType.Validation);

            var category = new Category
            {
                Name = dto.Name,
                Description = dto.Description,
                Icon = dto.Icon
            };

            await categoryRepository.AddAsync(category);
            cache.Remove(AllCategoriesCacheKey);

            return Result<string>.Ok("Category created successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating category. DTO: {@Dto}", dto);
            return Result<string>.Fail("Error creating category", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> UpdateAsync(int id, UpdateCategoryDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return Result<string>.Fail("Name is required", ErrorType.Validation);

            if (dto.Icon?.Length > 50)
                return Result<string>.Fail("Icon max length is 50", ErrorType.Validation);

            var existing = await categoryRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Category not found", ErrorType.NotFound);

            existing.Name = dto.Name;
            existing.Description = dto.Description;
            existing.Icon = dto.Icon;

            await categoryRepository.UpdateAsync(existing);
            cache.Remove(AllCategoriesCacheKey);

            return Result<string>.Ok("Category updated successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating category {Id}", id);
            return Result<string>.Fail("Error updating category", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> DeleteAsync(int id)
    {
        try
        {
            var existing = await categoryRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Category not found", ErrorType.NotFound);

            await categoryRepository.DeleteAsync(existing);
            cache.Remove(AllCategoriesCacheKey);

            return Result<string>.Ok("Category deleted successfully");
        }
        catch (DbUpdateException ex)
        {
            // Course.CategoryId is Restrict on purpose - deleting a category that still has
            // courses assigned to it should not silently orphan or cascade-delete those courses.
            logger.LogWarning(ex, "Cannot delete category {Id}: still has courses assigned", id);
            return Result<string>.Fail(
                "Cannot delete this category: it still has courses assigned to it. Move or delete those courses first.",
                ErrorType.Conflict);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting category {Id}", id);
            return Result<string>.Fail("Error deleting category", ErrorType.Unknown);
        }
    }
}