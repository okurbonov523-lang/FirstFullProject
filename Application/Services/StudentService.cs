using Application.Common;
using Application.DTOs.StudentDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public class StudentService(
    IStudentRepository studentRepository,
    IUserRepository userRepository,
    IMemoryCache cache,
    ILogger<StudentService> logger) : IStudentService
{
    private const string AllStudentsCacheKey = "students_all";

    public async Task<PagedResult<GetStudentDto>> GetAllAsync()
    {
        if (cache.TryGetValue(AllStudentsCacheKey, out PagedResult<GetStudentDto>? cached))
            return cached!;

        var query = await studentRepository.GetAllAsync();
        var totalCount = await query.CountAsync();

        var students = await query.Select(MapProjection()).ToListAsync();

        var result = PagedResult<GetStudentDto>.Ok(students, totalCount, 1, totalCount);
        cache.Set(AllStudentsCacheKey, result, TimeSpan.FromMinutes(5));

        return result;
    }

    public async Task<PagedResult<GetStudentDto>> GetFilteredAsync(StudentFilterDto filter)
    {
        var query = await studentRepository.GetAllAsync();

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(s => s.User.FullName.ToLower().Contains(term) || s.User.Email.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync();

        var students = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(MapProjection())
            .ToListAsync();

        return PagedResult<GetStudentDto>.Ok(students, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<Result<GetStudentDto?>> GetByIdAsync(int id)
    {
        var student = await studentRepository.GetByIdAsync(id);
        if (student == null)
            return Result<GetStudentDto?>.Fail("Student not found", ErrorType.NotFound);

        return Result<GetStudentDto?>.Ok(MapToDto(student));
    }

    public async Task<Result<string>> CreateAsync(CreateStudentDto dto)
    {
        try
        {
            if (dto.UserId <= 0)
                return Result<string>.Fail("UserId is required", ErrorType.Validation);

            var user = await userRepository.GetByIdAsync(dto.UserId);
            if (user == null)
                return Result<string>.Fail("User not found", ErrorType.NotFound);

            if (user.Role != Roles.Student)
                return Result<string>.Fail("Only users with the Student role can have a student profile", ErrorType.Validation);

            var existing = await studentRepository.GetByUserIdAsync(dto.UserId);
            if (existing != null)
                return Result<string>.Fail("This user already has a student profile", ErrorType.Conflict);

            var student = new Student
            {
                UserId = dto.UserId,
                Bio = dto.Bio,
                ProfilePictureUrl = dto.ProfilePictureUrl,
                DateOfBirth = DateTimeHelper.EnsureUtc(dto.DateOfBirth)
            };

            await studentRepository.AddAsync(student);
            cache.Remove(AllStudentsCacheKey);

            return Result<string>.Ok("Student created successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating student. DTO: {@Dto}", dto);
            return Result<string>.Fail("Error creating student", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> UpdateAsync(int id, UpdateStudentDto dto, int currentUserId, string currentUserRole)
    {
        try
        {
            var existing = await studentRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Student not found", ErrorType.NotFound);

            if (currentUserRole == Roles.Student && existing.UserId != currentUserId)
                return Result<string>.Fail("You can only edit your own profile", ErrorType.Forbidden);

            if (dto.DateOfBirth.HasValue && dto.DateOfBirth.Value > DateTime.UtcNow)
                return Result<string>.Fail("Date of birth cannot be in the future", ErrorType.Validation);

            existing.Bio = dto.Bio;
            existing.ProfilePictureUrl = dto.ProfilePictureUrl;
            existing.DateOfBirth = DateTimeHelper.EnsureUtc(dto.DateOfBirth);

            await studentRepository.UpdateAsync(existing);
            cache.Remove(AllStudentsCacheKey);

            return Result<string>.Ok("Student updated successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating student {Id}", id);
            return Result<string>.Fail("Error updating student", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> DeleteAsync(int id)
    {
        try
        {
            var existing = await studentRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("Student not found", ErrorType.NotFound);

            await studentRepository.DeleteAsync(existing);
            cache.Remove(AllStudentsCacheKey);

            return Result<string>.Ok("Student deleted successfully");
        }
        catch (DbUpdateException ex)
        {
            // Payment rows reference Student with DeleteBehavior.Restrict on purpose - a student's
            // payment/financial history should never silently disappear just because their profile
            // is deleted. Surface that as a clear, actionable message instead of a generic 500.
            logger.LogWarning(ex, "Cannot delete student {Id}: referenced by other records", id);
            return Result<string>.Fail(
                "Cannot delete this student: they have payment history on the platform. Deactivate the account instead of deleting it.",
                ErrorType.Conflict);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting student {Id}", id);
            return Result<string>.Fail("Error deleting student", ErrorType.Unknown);
        }
    }

    private static System.Linq.Expressions.Expression<Func<Student, GetStudentDto>> MapProjection() => s => new GetStudentDto
    {
        Id = s.Id,
        UserId = s.UserId,
        FullName = s.User.FullName,
        Email = s.User.Email,
        PhoneNumber = s.User.PhoneNumber,
        Bio = s.Bio,
        ProfilePictureUrl = s.ProfilePictureUrl,
        DateOfBirth = s.DateOfBirth,
        IsActive = s.User.IsActive
    };

    private static GetStudentDto MapToDto(Student s) => new()
    {
        Id = s.Id,
        UserId = s.UserId,
        FullName = s.User.FullName,
        Email = s.User.Email,
        PhoneNumber = s.User.PhoneNumber,
        Bio = s.Bio,
        ProfilePictureUrl = s.ProfilePictureUrl,
        DateOfBirth = s.DateOfBirth,
        IsActive = s.User.IsActive
    };
}