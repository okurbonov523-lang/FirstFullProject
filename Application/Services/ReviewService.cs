using Application.Common;
using Application.DTOs.ReviewDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public class ReviewService(
    IReviewRepository reviewRepository,
    IStudentRepository studentRepository,
    IMemoryCache cache,
    ILogger<ReviewService> logger) : IReviewService
{
    private const string AllReviewsCacheKey = "reviews_all";

    public async Task<PagedResult<GetReviewDto>> GetAllAsync()
    {
        if (cache.TryGetValue(AllReviewsCacheKey, out PagedResult<GetReviewDto>? cached))
            return cached!;

        var query = await reviewRepository.GetAllAsync();
        var totalCount = await query.CountAsync();

        var reviews = await query
            .Select(r => new GetReviewDto
            {
                Id = r.Id,
                CourseId = r.CourseId,
                CourseTitle = r.Course.Title,
                StudentId = r.StudentId,
                StudentName = r.Student.User.FullName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        var result = PagedResult<GetReviewDto>.Ok(reviews, totalCount, 1, totalCount);
        cache.Set(AllReviewsCacheKey, result, TimeSpan.FromMinutes(10));

        return result;
    }

    public async Task<PagedResult<GetReviewDto>> GetFilteredAsync(ReviewFilterDto filter)
    {
        var query = await reviewRepository.GetAllAsync();

        if (filter.CourseId.HasValue)
            query = query.Where(r => r.CourseId == filter.CourseId.Value);

        var totalCount = await query.CountAsync();

        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new GetReviewDto
            {
                Id = r.Id,
                CourseId = r.CourseId,
                CourseTitle = r.Course.Title,
                StudentId = r.StudentId,
                StudentName = r.Student.User.FullName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return PagedResult<GetReviewDto>.Ok(reviews, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<Result<GetReviewDto?>> GetByIdAsync(int id)
    {
        var review = await reviewRepository.GetByIdAsync(id);
        if (review == null)
            return Result<GetReviewDto?>.Fail("Review not found", ErrorType.NotFound);

        var dto = new GetReviewDto
        {
            Id = review.Id,
            CourseId = review.CourseId,
            CourseTitle = review.Course.Title,
            StudentId = review.StudentId,
            StudentName = review.Student.User.FullName,
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt
        };

        return Result<GetReviewDto?>.Ok(dto);
    }

    public async Task<Result<string>> CreateAsync(CreateReviewDto dto, int currentUserId, string currentUserRole)
    {
        try
        {
            if (dto.CourseId <= 0)
                return Result<string>.Fail("CourseId is required", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.Comment))
                return Result<string>.Fail("Comment is required", ErrorType.Validation);

            if (dto.Rating is < 1 or > 5)
                return Result<string>.Fail("Rating must be between 1 and 5", ErrorType.Validation);

            var student = await studentRepository.GetByUserIdAsync(currentUserId);
            if (student == null)
                return Result<string>.Fail("Student profile not found for the current user", ErrorType.NotFound);

            var review = new Review
            {
                CourseId = dto.CourseId,
                StudentId = student.Id,
                Rating = dto.Rating,
                Comment = dto.Comment
            };

            await reviewRepository.AddAsync(review);
            cache.Remove(AllReviewsCacheKey);

            return Result<string>.Ok("Review created successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating review. DTO: {@Dto}", dto);
            return Result<string>.Fail("Error creating review", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> UpdateAsync(int id, UpdateReviewDto dto, int currentUserId, string currentUserRole)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Comment))
                return Result<string>.Fail("Comment is required", ErrorType.Validation);

            if (dto.Rating is < 1 or > 5)
                return Result<string>.Fail("Rating must be between 1 and 5", ErrorType.Validation);

            var existing = await reviewRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Review not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Student)
            {
                var student = await studentRepository.GetByUserIdAsync(currentUserId);
                if (student == null || existing.StudentId != student.Id)
                    return Result<string>.Fail("You can only edit your own reviews", ErrorType.Forbidden);
            }

            existing.Rating = dto.Rating;
            existing.Comment = dto.Comment;

            await reviewRepository.UpdateAsync(existing);
            cache.Remove(AllReviewsCacheKey);

            return Result<string>.Ok("Review updated successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating review {Id}", id);
            return Result<string>.Fail("Error updating review", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole)
    {
        try
        {
            var existing = await reviewRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Review not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Student)
            {
                var student = await studentRepository.GetByUserIdAsync(currentUserId);
                if (student == null || existing.StudentId != student.Id)
                    return Result<string>.Fail("You can only delete your own reviews", ErrorType.Forbidden);
            }

            await reviewRepository.DeleteAsync(existing);
            cache.Remove(AllReviewsCacheKey);

            return Result<string>.Ok("Review deleted successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting review {Id}", id);
            return Result<string>.Fail("Error deleting review", ErrorType.Unknown);
        }
    }
}