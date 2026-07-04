using Application.Common;
using Application.DTOs.CourseDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public class CourseService(
    ICourseRepository courseRepository,
    IUserRepository userRepository,
    IMemoryCache cache,
    ILogger<CourseService> logger) : ICourseService
{
    private const string AllCoursesCacheKey = "courses_all";

    public async Task<PagedResult<GetCourseDto>> GetAllAsync()
    {
        try
        {
            if (cache.TryGetValue(AllCoursesCacheKey, out PagedResult<GetCourseDto>? cached))
                return cached!;

            var query = await courseRepository.GetAllAsync();
            var totalCount = await query.CountAsync();

            var courses = await query
                .Select(c => new GetCourseDto
                {
                    Id = c.Id,
                    Title = c.Title,
                    Description = c.Description,
                    ThumbnailPath = c.ThumbnailPath,
                    Price = c.Price,
                    Level = c.Level.ToString(),
                    IsPublished = c.IsPublished,
                    CategoryId = c.CategoryId,
                    CategoryName = c.Category.Name,
                    InstructorId = c.InstructorId,
                    InstructorName = c.Instructor.FullName,
                    CreatedAt = c.CreatedAt,
                    StudentCount = c.Enrollments.Count,
                    AverageRating = c.Reviews.Any() ? c.Reviews.Average(r => r.Rating) : 0
                })
                .ToListAsync();

            var result = PagedResult<GetCourseDto>.Ok(courses, totalCount, 1, totalCount);
            cache.Set(AllCoursesCacheKey, result, TimeSpan.FromMinutes(10));

            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving all courses");
            throw;
        }
    }

    public async Task<PagedResult<GetCourseDto>> GetFilteredAsync(CourseFilterDto filter)
    {
        var query = await courseRepository.GetAllAsync();

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(c => c.Title.ToLower().Contains(term) ||
                                     (c.Description.ToLower().Contains(term)));
        }

        if (filter.CategoryId.HasValue)
            query = query.Where(c => c.CategoryId == filter.CategoryId.Value);

        if (filter.InstructorId.HasValue)
            query = query.Where(c => c.InstructorId == filter.InstructorId.Value);

        if (filter.Level.HasValue)
            query = query.Where(c => (int)c.Level == filter.Level.Value);

        if (filter.MinPrice.HasValue)
            query = query.Where(c => c.Price >= filter.MinPrice.Value);

        if (filter.MaxPrice.HasValue)
            query = query.Where(c => c.Price <= filter.MaxPrice.Value);

        if (filter.IsPublished.HasValue)
            query = query.Where(c => c.IsPublished == filter.IsPublished.Value);

        var totalCount = await query.CountAsync();

        var courses = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(c => new GetCourseDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                ThumbnailPath = c.ThumbnailPath,
                Price = c.Price,
                Level = c.Level.ToString(),
                IsPublished = c.IsPublished,
                CategoryId = c.CategoryId,
                CategoryName = c.Category.Name,
                InstructorId = c.InstructorId,
                InstructorName = c.Instructor.FullName,
                CreatedAt = c.CreatedAt,
                StudentCount = c.Enrollments.Count,
                AverageRating = c.Reviews.Any() ? c.Reviews.Average(r => r.Rating) : 0
            })
            .ToListAsync();

        return PagedResult<GetCourseDto>.Ok(courses, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<Result<GetCourseDto?>> GetByIdAsync(int id)
    {
        var course = await courseRepository.GetByIdAsync(id);
        if (course == null)
            return Result<GetCourseDto?>.Fail("Course not found", ErrorType.NotFound);

        var dto = new GetCourseDto
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            ThumbnailPath = course.ThumbnailPath,
            Price = course.Price,
            Level = course.Level.ToString(),
            IsPublished = course.IsPublished,
            CategoryId = course.CategoryId,
            CategoryName = course.Category.Name,
            InstructorId = course.InstructorId,
            InstructorName = course.Instructor.FullName,
            CreatedAt = course.CreatedAt,
            StudentCount = course.Enrollments.Count,
            AverageRating = course.Reviews.Count != 0 ? course.Reviews.Average(r => r.Rating) : 0
        };

        return Result<GetCourseDto?>.Ok(dto);
    }

    public async Task<Result<string>> CreateAsync(CreateCourseDto dto, int currentUserId, string currentUserRole)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return Result<string>.Fail("Title is required", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.Description))
                return Result<string>.Fail("Description is required", ErrorType.Validation);

            if (!Enum.IsDefined(typeof(CourseLevel), dto.Level))
                return Result<string>.Fail("Level is invalid", ErrorType.Validation);

            if (dto.Price < 0)
                return Result<string>.Fail("Price cannot be negative", ErrorType.Validation);

            int instructorId = dto.InstructorId;

            if (currentUserRole == Roles.Instructor)
            {
                // Instructors can only create courses under their own name.
                instructorId = currentUserId;
            }
            else
            {
                var instructor = await userRepository.GetByIdAsync(instructorId);
                if (instructor == null || instructor.Role != Roles.Instructor)
                    return Result<string>.Fail("InstructorId must reference an existing instructor", ErrorType.Validation);
            }

            var course = new Course
            {
                Title = dto.Title,
                Description = dto.Description,
                Price = dto.Price,
                Level = (CourseLevel)dto.Level,
                CategoryId = dto.CategoryId,
                InstructorId = instructorId,
                IsPublished = false
            };

            await courseRepository.AddAsync(course);
            cache.Remove(AllCoursesCacheKey);

            return Result<string>.Ok("Course created successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating course. DTO: {@Dto}", dto);
            return Result<string>.Fail("Error creating course", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> UpdateAsync(int id, UpdateCourseDto dto, int currentUserId, string currentUserRole)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return Result<string>.Fail("Title is required", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.Description))
                return Result<string>.Fail("Description is required", ErrorType.Validation);

            if (!Enum.IsDefined(typeof(CourseLevel), dto.Level))
                return Result<string>.Fail("Level is invalid", ErrorType.Validation);

            if (dto.Price < 0)
                return Result<string>.Fail("Price cannot be negative", ErrorType.Validation);

            var existing = await courseRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Course not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Instructor && existing.InstructorId != currentUserId)
                return Result<string>.Fail("You can only edit your own courses", ErrorType.Forbidden);

            existing.Title = dto.Title;
            existing.Description = dto.Description;
            existing.Price = dto.Price;
            existing.Level = (CourseLevel)dto.Level;
            existing.CategoryId = dto.CategoryId;
            existing.UpdatedAt = DateTime.UtcNow;

            await courseRepository.UpdateAsync(existing);
            cache.Remove(AllCoursesCacheKey);

            return Result<string>.Ok("Course updated successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating course {Id}", id);
            return Result<string>.Fail("Error updating course", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> SetPublishedAsync(int id, bool isPublished, int currentUserId, string currentUserRole)
    {
        try
        {
            var existing = await courseRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Course not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Instructor && existing.InstructorId != currentUserId)
                return Result<string>.Fail("You can only edit your own courses", ErrorType.Forbidden);

            existing.IsPublished = isPublished;
            existing.UpdatedAt = DateTime.UtcNow;

            await courseRepository.UpdateAsync(existing);
            cache.Remove(AllCoursesCacheKey);

            return Result<string>.Ok(isPublished ? "Course published successfully" : "Course unpublished successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error publishing course {Id}", id);
            return Result<string>.Fail("Error publishing course", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole)
    {
        try
        {
            var existing = await courseRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Course not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Instructor && existing.InstructorId != currentUserId)
                return Result<string>.Fail("You can only delete your own courses", ErrorType.Forbidden);

            await courseRepository.DeleteAsync(existing);
            cache.Remove(AllCoursesCacheKey);

            return Result<string>.Ok("Course deleted successfully");
        }
        catch (DbUpdateException ex)
        {
            // Payment.CourseId is Restrict on purpose - a course's payment history should not
            // silently disappear just because the course itself is deleted.
            logger.LogWarning(ex, "Cannot delete course {Id}: still has payment history", id);
            return Result<string>.Fail(
                "Cannot delete this course: it has payment history. Unpublish it instead of deleting it.",
                ErrorType.Conflict);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting course {Id}", id);
            return Result<string>.Fail("Error deleting course", ErrorType.Unknown);
        }
    }
}