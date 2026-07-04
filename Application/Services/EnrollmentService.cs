using Application.Common;
using Application.DTOs.EnrollmentDto;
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

public class EnrollmentService(
    IEnrollmentRepository enrollmentRepository,
    IStudentRepository studentRepository,
    ICourseRepository courseRepository,
    ICourseGroupService courseGroupService,
    IMemoryCache cache,
    ILogger<EnrollmentService> logger) : IEnrollmentService
{
    private const string AllEnrollmentsCacheKey = "enrollments_all";

    public async Task<PagedResult<GetEnrollmentDto>> GetAllAsync()
    {
        try
        {
            if (cache.TryGetValue(AllEnrollmentsCacheKey, out PagedResult<GetEnrollmentDto>? cached))
                return cached!;

            var query = await enrollmentRepository.GetAllAsync();
            var totalCount = await query.CountAsync();

            var entities = await query.ToListAsync();
            var enrollments = entities.Select(MapToDto).ToList();

            var result = PagedResult<GetEnrollmentDto>.Ok(enrollments, totalCount, 1, totalCount);
            cache.Set(AllEnrollmentsCacheKey, result, TimeSpan.FromMinutes(5));

            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving all enrollments");
            throw;
        }
    }

    public async Task<PagedResult<GetEnrollmentDto>> GetFilteredAsync(EnrollmentFilterDto filter)
    {
        var query = await enrollmentRepository.GetAllAsync();

        if (filter.CourseId.HasValue)
            query = query.Where(e => e.CourseId == filter.CourseId.Value);

        if (filter.StudentId.HasValue)
            query = query.Where(e => e.StudentId == filter.StudentId.Value);

        if (!string.IsNullOrWhiteSpace(filter.Status))
            query = query.Where(e => e.Status.ToString() == filter.Status);

        var totalCount = await query.CountAsync();

        var entities = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();
        var enrollments = entities.Select(MapToDto).ToList();

        return PagedResult<GetEnrollmentDto>.Ok(enrollments, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<PagedResult<GetEnrollmentDto>> GetMyAsync(int currentUserId, EnrollmentFilterDto filter)
    {
        var student = await studentRepository.GetByUserIdAsync(currentUserId);
        if (student == null)
            return PagedResult<GetEnrollmentDto>.Ok([], 0, filter.Page, filter.PageSize);

        filter.StudentId = student.Id;
        return await GetFilteredAsync(filter);
    }

    public async Task<Result<GetEnrollmentDto?>> GetByIdAsync(int id)
    {
        var enrollment = await enrollmentRepository.GetByIdAsync(id);
        if (enrollment == null)
            return Result<GetEnrollmentDto?>.Fail("Enrollment not found", ErrorType.NotFound);

        return Result<GetEnrollmentDto?>.Ok(MapToDto(enrollment));
    }

    public async Task<Result<string>> CreateAsync(CreateEnrollmentDto dto, int currentUserId, string currentUserRole)
    {
        try
        {
            if (dto.CourseId <= 0)
                return Result<string>.Fail("CourseId is required", ErrorType.Validation);

            int studentId;

            if (currentUserRole == Roles.Student)
            {
                var student = await studentRepository.GetByUserIdAsync(currentUserId);
                if (student == null)
                    return Result<string>.Fail("Student profile not found for the current user", ErrorType.NotFound);

                studentId = student.Id;
            }
            else
            {
                if (dto.StudentId <= 0)
                    return Result<string>.Fail("StudentId is required", ErrorType.Validation);

                studentId = dto.StudentId;
            }

            var enrollment = new Enrollment
            {
                CourseId = dto.CourseId,
                StudentId = studentId,
                Status = EnrollmentStatus.Active
            };

            await enrollmentRepository.AddAsync(enrollment);
            cache.Remove(AllEnrollmentsCacheKey);

            var course = await courseRepository.GetByIdAsync(dto.CourseId);
            var enrolledStudent = await studentRepository.GetByIdAsync(studentId);
            if (course != null && enrolledStudent != null)
                await courseGroupService.EnsureEnrollmentGroupsAsync(course.Id, course.InstructorId, enrolledStudent.UserId);

            return Result<string>.Ok("Enrollment created successfully");
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Duplicate or invalid enrollment. DTO: {@Dto}", dto);
            return Result<string>.Fail("Student is already enrolled in this course", ErrorType.Conflict);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating enrollment. DTO: {@Dto}", dto);
            return Result<string>.Fail("Error creating enrollment", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> UpdateAsync(int id, UpdateEnrollmentDto dto, int currentUserId, string currentUserRole)
    {
        try
        {
            if (dto.ProgressPercent is < 0 or > 100)
                return Result<string>.Fail("ProgressPercent must be between 0 and 100", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.Status) || !Enum.TryParse<EnrollmentStatus>(dto.Status, out var status))
                return Result<string>.Fail("Status is invalid", ErrorType.Validation);

            var existing = await enrollmentRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Enrollment not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Student)
            {
                var student = await studentRepository.GetByUserIdAsync(currentUserId);
                if (student == null || existing.StudentId != student.Id)
                    return Result<string>.Fail("You can only update your own enrollments", ErrorType.Forbidden);
            }

            existing.ProgressPercent = dto.ProgressPercent;
            existing.Status = status;
            if (status == EnrollmentStatus.Completed && existing.CompletedAt == null)
                existing.CompletedAt = DateTime.UtcNow;

            await enrollmentRepository.UpdateAsync(existing);
            cache.Remove(AllEnrollmentsCacheKey);

            return Result<string>.Ok("Enrollment updated successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating enrollment {Id}", id);
            return Result<string>.Fail("Error updating enrollment", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> DeleteAsync(int id)
    {
        try
        {
            var existing = await enrollmentRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Enrollment not found", ErrorType.NotFound);

            await enrollmentRepository.DeleteAsync(existing);
            cache.Remove(AllEnrollmentsCacheKey);

            return Result<string>.Ok("Enrollment deleted successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting enrollment {Id}", id);
            return Result<string>.Fail("Error deleting enrollment", ErrorType.Unknown);
        }
    }

    private static GetEnrollmentDto MapToDto(Enrollment e) => new()
    {
        Id = e.Id,
        CourseId = e.CourseId,
        CourseTitle = e.Course.Title,
        StudentId = e.StudentId,
        StudentName = e.Student.User.FullName,
        EnrolledAt = e.EnrolledAt,
        CompletedAt = e.CompletedAt,
        Status = e.Status.ToString(),
        ProgressPercent = e.ProgressPercent
    };
}