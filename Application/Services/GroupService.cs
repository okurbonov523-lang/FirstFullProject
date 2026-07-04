using Application.Common;
using Application.DTOs.GroupDto;
using Application.DTOs.StudentDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class GroupService(
    IGroupRepository groupRepository,
    IEnrollmentRepository enrollmentRepository,
    IStudentRepository studentRepository,
    IUserRepository userRepository) : IGroupService
{
    public async Task<PagedResult<GetGroupDto>> GetFilteredAsync(GroupFilterDto filter)
    {
        var query = await groupRepository.GetAllAsync();
        query = ApplyFilter(query, filter);

        var totalCount = await query.CountAsync();

        var groups = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(MapProjection())
            .ToListAsync();

        return PagedResult<GetGroupDto>.Ok(groups, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<PagedResult<GetGroupDto>> GetMyAsync(int currentUserId, string currentUserRole, GroupFilterDto filter)
    {
        var query = await groupRepository.GetAllAsync();

        if (currentUserRole == Roles.Instructor)
        {
            query = query.Where(g => g.InstructorId == currentUserId);
        }
        else if (currentUserRole == Roles.Student)
        {
            var student = await studentRepository.GetByUserIdAsync(currentUserId);
            if (student == null)
                return PagedResult<GetGroupDto>.Ok([], 0, filter.Page, filter.PageSize);

            query = query.Where(g => g.Enrollments.Any(e => e.StudentId == student.Id));
        }

        query = ApplyFilter(query, filter);

        var totalCount = await query.CountAsync();

        var groups = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(MapProjection())
            .ToListAsync();

        return PagedResult<GetGroupDto>.Ok(groups, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<Result<GetGroupDto?>> GetByIdAsync(int id, int currentUserId, string currentUserRole)
    {
        var group = await groupRepository.GetByIdAsync(id);
        if (group == null)
            return Result<GetGroupDto?>.Fail("Group not found", ErrorType.NotFound);

        var access = await CheckAccessAsync(group, currentUserId, currentUserRole);
        if (access != null)
            return Result<GetGroupDto?>.Fail(access, ErrorType.Forbidden);

        return Result<GetGroupDto?>.Ok(MapToDto(group));
    }

    public async Task<Result<List<GetStudentDto>>> GetStudentsAsync(int groupId, int currentUserId, string currentUserRole)
    {
        var group = await groupRepository.GetByIdAsync(groupId);
        if (group == null)
            return Result<List<GetStudentDto>>.Fail("Group not found", ErrorType.NotFound);

        var access = await CheckAccessAsync(group, currentUserId, currentUserRole);
        if (access != null)
            return Result<List<GetStudentDto>>.Fail(access, ErrorType.Forbidden);

        var students = group.Enrollments
            .Select(e => new GetStudentDto
            {
                Id = e.Student.Id,
                UserId = e.Student.UserId,
                FullName = e.Student.User.FullName,
                Email = e.Student.User.Email,
                Bio = e.Student.Bio,
                ProfilePictureUrl = e.Student.ProfilePictureUrl,
                DateOfBirth = e.Student.DateOfBirth
            })
            .ToList();

        return Result<List<GetStudentDto>>.Ok(students);
    }

    public async Task<Result<string>> CreateAsync(CreateGroupDto dto, int currentUserId, string currentUserRole)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result<string>.Fail("Name is required", ErrorType.Validation);

        if (dto.CourseId <= 0)
            return Result<string>.Fail("CourseId is required", ErrorType.Validation);

        int instructorId = dto.InstructorId;

        if (currentUserRole == Roles.Instructor)
        {
            instructorId = currentUserId;
        }
        else
        {
            var instructor = await userRepository.GetByIdAsync(instructorId);
            if (instructor == null || instructor.Role != Roles.Instructor)
                return Result<string>.Fail("InstructorId must reference an existing instructor", ErrorType.Validation);
        }

        var group = new Group
        {
            Name = dto.Name,
            CourseId = dto.CourseId,
            InstructorId = instructorId,
            StartDate = DateTimeHelper.EnsureUtc(dto.StartDate),
            EndDate = DateTimeHelper.EnsureUtc(dto.EndDate),
            IsActive = true
        };

        await groupRepository.AddAsync(group);
        return Result<string>.Ok("Group created successfully");
    }

    public async Task<Result<string>> UpdateAsync(int id, UpdateGroupDto dto, int currentUserId, string currentUserRole)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result<string>.Fail("Name is required", ErrorType.Validation);

        var existing = await groupRepository.GetByIdAsync(id);
        if (existing == null)
            return Result<string>.Fail("Group not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && existing.InstructorId != currentUserId)
            return Result<string>.Fail("You can only edit your own groups", ErrorType.Forbidden);

        existing.Name = dto.Name;
        existing.StartDate = DateTimeHelper.EnsureUtc(dto.StartDate);
        existing.EndDate = DateTimeHelper.EnsureUtc(dto.EndDate);
        existing.IsActive = dto.IsActive;

        await groupRepository.UpdateAsync(existing);
        return Result<string>.Ok("Group updated successfully");
    }

    public async Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole)
    {
        var existing = await groupRepository.GetByIdAsync(id);
        if (existing == null)
            return Result<string>.Fail("Group not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && existing.InstructorId != currentUserId)
            return Result<string>.Fail("You can only delete your own groups", ErrorType.Forbidden);

        await groupRepository.DeleteAsync(existing);
        return Result<string>.Ok("Group deleted successfully");
    }

    public async Task<Result<string>> AddStudentAsync(int groupId, int studentId, int currentUserId, string currentUserRole)
    {
        var group = await groupRepository.GetByIdAsync(groupId);
        if (group == null)
            return Result<string>.Fail("Group not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && group.InstructorId != currentUserId)
            return Result<string>.Fail("You can only manage your own groups", ErrorType.Forbidden);

        var enrollmentQuery = await enrollmentRepository.GetAllAsync();
        var enrollment = await enrollmentQuery
            .FirstOrDefaultAsync(e => e.StudentId == studentId && e.CourseId == group.CourseId);

        if (enrollment == null)
            return Result<string>.Fail("Student is not enrolled in this group's course", ErrorType.Validation);

        if (enrollment.GroupId == groupId)
            return Result<string>.Fail("Student is already in this group", ErrorType.Conflict);

        enrollment.GroupId = groupId;
        await enrollmentRepository.UpdateAsync(enrollment);

        return Result<string>.Ok("Student added to group");
    }

    public async Task<Result<string>> RemoveStudentAsync(int groupId, int studentId, int currentUserId, string currentUserRole)
    {
        var group = await groupRepository.GetByIdAsync(groupId);
        if (group == null)
            return Result<string>.Fail("Group not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && group.InstructorId != currentUserId)
            return Result<string>.Fail("You can only manage your own groups", ErrorType.Forbidden);

        var enrollment = group.Enrollments.FirstOrDefault(e => e.StudentId == studentId);
        if (enrollment == null)
            return Result<string>.Fail("Student is not a member of this group", ErrorType.NotFound);

        enrollment.GroupId = null;
        await enrollmentRepository.UpdateAsync(enrollment);

        return Result<string>.Ok("Student removed from group");
    }

    internal async Task<string?> CheckAccessAsync(Group group, int currentUserId, string currentUserRole)
    {
        if (currentUserRole == Roles.Admin)
            return null;

        if (currentUserRole == Roles.Instructor)
            return group.InstructorId == currentUserId ? null : "You do not have access to this group";

        if (currentUserRole == Roles.Student)
        {
            var student = await studentRepository.GetByUserIdAsync(currentUserId);
            return student != null && group.Enrollments.Any(e => e.StudentId == student.Id)
                ? null
                : "You do not have access to this group";
        }

        return "Access denied";
    }

    private static IQueryable<Group> ApplyFilter(IQueryable<Group> query, GroupFilterDto filter)
    {
        if (filter.CourseId.HasValue)
            query = query.Where(g => g.CourseId == filter.CourseId.Value);

        if (filter.InstructorId.HasValue)
            query = query.Where(g => g.InstructorId == filter.InstructorId.Value);

        if (filter.IsActive.HasValue)
            query = query.Where(g => g.IsActive == filter.IsActive.Value);

        return query;
    }

    private static System.Linq.Expressions.Expression<Func<Group, GetGroupDto>> MapProjection() => g => new GetGroupDto
    {
        Id = g.Id,
        Name = g.Name,
        CourseId = g.CourseId,
        CourseTitle = g.Course.Title,
        InstructorId = g.InstructorId,
        InstructorName = g.Instructor.FullName,
        StartDate = g.StartDate,
        EndDate = g.EndDate,
        IsActive = g.IsActive,
        StudentCount = g.Enrollments.Count
    };

    private static GetGroupDto MapToDto(Group g) => new()
    {
        Id = g.Id,
        Name = g.Name,
        CourseId = g.CourseId,
        CourseTitle = g.Course.Title,
        InstructorId = g.InstructorId,
        InstructorName = g.Instructor.FullName,
        StartDate = g.StartDate,
        EndDate = g.EndDate,
        IsActive = g.IsActive,
        StudentCount = g.Enrollments.Count
    };
}
