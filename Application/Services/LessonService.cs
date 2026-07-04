using Application.Common;
using Application.DTOs.LessonDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public class LessonService(
    ILessonRepository lessonRepository,
    ICourseRepository courseRepository,
    ILogger<LessonService> logger) : ILessonService
{
    public async Task<PagedResult<GetLessonDto>> GetAllAsync()
    {
        var query = await lessonRepository.GetAllAsync();
        var totalCount = await query.CountAsync();

        var lessons = await query
            .Select(l => new GetLessonDto
            {
                Id = l.Id,
                CourseId = l.CourseId,
                Title = l.Title,
                Description = l.Description,
                VideoUrl = l.VideoUrl,
                Content = l.Content,
                Order = l.Order,
                DurationMinutes = l.DurationMinutes
            })
            .ToListAsync();

        return PagedResult<GetLessonDto>.Ok(lessons, totalCount, 1, totalCount);
    }

    public async Task<PagedResult<GetLessonDto>> GetFilteredAsync(LessonFilterDto filter)
    {
        var query = await lessonRepository.GetAllAsync();

        if (filter.CourseId > 0)
            query = query.Where(l => l.CourseId == filter.CourseId);

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(l => l.Title.ToLower().Contains(term));
        }

        query = query.OrderBy(l => l.Order);

        var totalCount = await query.CountAsync();

        var lessons = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(l => new GetLessonDto
            {
                Id = l.Id,
                CourseId = l.CourseId,
                Title = l.Title,
                Description = l.Description,
                VideoUrl = l.VideoUrl,
                Content = l.Content,
                Order = l.Order,
                DurationMinutes = l.DurationMinutes
            })
            .ToListAsync();

        return PagedResult<GetLessonDto>.Ok(lessons, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<Result<GetLessonDto?>> GetByIdAsync(int id)
    {
        var lesson = await lessonRepository.GetByIdAsync(id);
        if (lesson == null)
            return Result<GetLessonDto?>.Fail("Lesson not found", ErrorType.NotFound);

        var dto = new GetLessonDto
        {
            Id = lesson.Id,
            CourseId = lesson.CourseId,
            Title = lesson.Title,
            Description = lesson.Description,
            VideoUrl = lesson.VideoUrl,
            Content = lesson.Content,
            Order = lesson.Order,
            DurationMinutes = lesson.DurationMinutes
        };

        return Result<GetLessonDto?>.Ok(dto);
    }

    public async Task<Result<string>> CreateAsync(CreateLessonDto dto, int currentUserId, string currentUserRole)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return Result<string>.Fail("Title is required", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.Description))
                return Result<string>.Fail("Description is required", ErrorType.Validation);

            if (dto.DurationMinutes < 0)
                return Result<string>.Fail("DurationMinutes cannot be negative", ErrorType.Validation);

            if (dto.CourseId <= 0)
                return Result<string>.Fail("CourseId is required", ErrorType.Validation);

            if (dto.Order < 0)
                return Result<string>.Fail("Order cannot be negative", ErrorType.Validation);

            var course = await courseRepository.GetByIdAsync(dto.CourseId);
            if (course == null)
                return Result<string>.Fail("Course not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Instructor && course.InstructorId != currentUserId)
                return Result<string>.Fail("You can only add lessons to your own courses", ErrorType.Forbidden);

            var lesson = new Lesson
            {
                Title = dto.Title,
                Description = dto.Description,
                VideoUrl = dto.VideoUrl,
                Content = dto.Content,
                Order = dto.Order,
                DurationMinutes = dto.DurationMinutes,
                CourseId = dto.CourseId
            };

            await lessonRepository.AddAsync(lesson);
            return Result<string>.Ok("Lesson created successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating lesson. DTO: {@Dto}", dto);
            return Result<string>.Fail("Error creating lesson", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> UpdateAsync(int id, UpdateLessonDto dto, int currentUserId, string currentUserRole)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return Result<string>.Fail("Title is required", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.Description))
                return Result<string>.Fail("Description is required", ErrorType.Validation);

            if (dto.DurationMinutes < 0)
                return Result<string>.Fail("DurationMinutes cannot be negative", ErrorType.Validation);

            if (dto.Order < 0)
                return Result<string>.Fail("Order cannot be negative", ErrorType.Validation);

            var existing = await lessonRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Lesson not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Instructor && existing.Course.InstructorId != currentUserId)
                return Result<string>.Fail("You can only edit lessons of your own courses", ErrorType.Forbidden);

            existing.Title = dto.Title;
            existing.Description = dto.Description;
            existing.VideoUrl = dto.VideoUrl;
            existing.Content = dto.Content;
            existing.Order = dto.Order;
            existing.DurationMinutes = dto.DurationMinutes;

            await lessonRepository.UpdateAsync(existing);
            return Result<string>.Ok("Lesson updated successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating lesson {Id}", id);
            return Result<string>.Fail("Error updating lesson", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole)
    {
        try
        {
            var existing = await lessonRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Lesson not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Instructor && existing.Course.InstructorId != currentUserId)
                return Result<string>.Fail("You can only delete lessons of your own courses", ErrorType.Forbidden);

            await lessonRepository.DeleteAsync(existing);
            return Result<string>.Ok("Lesson deleted successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting lesson {Id}", id);
            return Result<string>.Fail("Error deleting lesson", ErrorType.Unknown);
        }
    }
}