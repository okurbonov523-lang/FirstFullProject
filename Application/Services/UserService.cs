using Application.Common;
using Application.DTOs.UserDto;
using Application.Interfaces;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public class UserService(
    IUserRepository userRepository,
    IStudentRepository studentRepository,
    IUnitOfWork unitOfWork,
    IMemoryCache cache,
    ILogger<UserService> logger) : IUserService
{
    private const string AllUsersCacheKey = "users_all";

    public async Task<PagedResult<GetUserDto>> GetAllAsync()
    {
        if (cache.TryGetValue(AllUsersCacheKey, out PagedResult<GetUserDto>? cached))
            return cached!;

        var query = await userRepository.GetAllAsync();
        var totalCount = await query.CountAsync();

        var users = await query.Select(MapProjection()).ToListAsync();

        var result = PagedResult<GetUserDto>.Ok(users, totalCount, 1, totalCount);
        cache.Set(AllUsersCacheKey, result, TimeSpan.FromMinutes(5));

        return result;
    }

    public async Task<PagedResult<GetUserDto>> GetFilteredAsync(UserFilterDto filter)
    {
        var query = await userRepository.GetAllAsync();

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(term) || u.Email.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filter.Role))
            query = query.Where(u => u.Role == filter.Role);

        if (filter.IsActive.HasValue)
            query = query.Where(u => u.IsActive == filter.IsActive.Value);

        var totalCount = await query.CountAsync();

        var users = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(MapProjection())
            .ToListAsync();

        return PagedResult<GetUserDto>.Ok(users, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<Result<GetUserDto?>> GetByIdAsync(int id)
    {
        var user = await userRepository.GetByIdAsync(id);
        if (user == null)
            return Result<GetUserDto?>.Fail("User not found", ErrorType.NotFound);

        return Result<GetUserDto?>.Ok(MapToDto(user));
    }

    public async Task<Result<string>> CreateAsync(CreateUserDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
                return Result<string>.Fail("Email is required", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.FullName))
                return Result<string>.Fail("FullName is required", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
                return Result<string>.Fail("Password must be at least 6 characters", ErrorType.Validation);

            if (!Roles.IsValid(dto.Role))
                return Result<string>.Fail($"Role must be one of: {string.Join(", ", Roles.All)}", ErrorType.Validation);

            var existing = await userRepository.GetByEmailAsync(dto.Email);
            if (existing != null)
                return Result<string>.Fail("User with this email already exists", ErrorType.Conflict);

            var user = new User
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = dto.Role,
                PhoneNumber = dto.PhoneNumber,
                IsActive = true
            };

            await unitOfWork.ExecuteTransactionAsync(async () =>
            {
                await userRepository.AddAsync(user);

                if (dto.Role == Roles.Student)
                    await studentRepository.AddAsync(new Student { UserId = user.Id });
            });

            cache.Remove(AllUsersCacheKey);

            return Result<string>.Ok("User created successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating user with email {Email}", dto.Email);
            return Result<string>.Fail("Error creating user", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> UpdateAsync(int id, UpdateUserDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.FullName))
                return Result<string>.Fail("FullName is required", ErrorType.Validation);

            var existing = await userRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("User not found", ErrorType.NotFound);

            existing.FullName = dto.FullName;
            existing.PhoneNumber = dto.PhoneNumber;
            existing.IsActive = dto.IsActive;

            await userRepository.UpdateAsync(existing);
            cache.Remove(AllUsersCacheKey);

            return Result<string>.Ok("User updated successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating user {Id}", id);
            return Result<string>.Fail("Error updating user", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> DeleteAsync(int id)
    {
        try
        {
            var existing = await userRepository.GetByIdAsync(id);
            if (existing == null)
                return Result<string>.Fail("User not found", ErrorType.NotFound);

            await userRepository.DeleteAsync(existing);
            cache.Remove(AllUsersCacheKey);

            return Result<string>.Ok("User deleted successfully");
        }
        catch (DbUpdateException ex)
        {
            // Course.InstructorId (and a Student's Payments, cascaded down from User) are Restrict
            // on purpose - deleting an instructor who has courses, or a student with payment
            // history, should not silently cascade. Surface it clearly instead of a generic 500.
            logger.LogWarning(ex, "Cannot delete user {Id}: referenced by other records", id);
            return Result<string>.Fail(
                "Cannot delete this user: they still have courses, enrollments or payments linked to their account. Deactivate the account instead of deleting it.",
                ErrorType.Conflict);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting user {Id}", id);
            return Result<string>.Fail("Error deleting user", ErrorType.Unknown);
        }
    }

    private static System.Linq.Expressions.Expression<Func<User, GetUserDto>> MapProjection() => u => new GetUserDto
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role,
        PhoneNumber = u.PhoneNumber,
        AvatarUrl = u.AvatarUrl,
        IsActive = u.IsActive,
        RegisteredAt = u.RegisteredAt
    };

    private static GetUserDto MapToDto(User u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role,
        PhoneNumber = u.PhoneNumber,
        AvatarUrl = u.AvatarUrl,
        IsActive = u.IsActive,
        RegisteredAt = u.RegisteredAt
    };
}