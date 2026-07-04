using Application.Common;
using Application.DTOs.AttendanceDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class AttendanceService(
    IAttendanceRepository attendanceRepository,
    IGroupRepository groupRepository,
    IStudentRepository studentRepository,
    IStudentStatisticService studentStatisticService) : IAttendanceService
{
    public async Task<Result<string>> MarkAsync(int groupId, MarkAttendanceDto dto, int currentUserId, string currentUserRole)
    {
        var group = await groupRepository.GetByIdAsync(groupId);
        if (group == null)
            return Result<string>.Fail("Group not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && group.InstructorId != currentUserId)
            return Result<string>.Fail("You can only mark attendance for your own groups", ErrorType.Forbidden);

        if (dto.Entries.Count == 0)
            return Result<string>.Fail("At least one attendance entry is required", ErrorType.Validation);

        var groupStudentIds = group.Enrollments.Select(e => e.StudentId).ToHashSet();

        foreach (var entry in dto.Entries)
        {
            if (!groupStudentIds.Contains(entry.StudentId))
                return Result<string>.Fail($"Student {entry.StudentId} is not a member of this group", ErrorType.Validation);

            if (!Enum.IsDefined(typeof(AttendanceStatus), entry.Status))
                return Result<string>.Fail("Invalid attendance status", ErrorType.Validation);
        }

        var sessionDate = DateTimeHelper.EnsureUtc(dto.SessionDate.Date);

        var records = dto.Entries.Select(entry => new AttendanceRecord
        {
            GroupId = groupId,
            StudentId = entry.StudentId,
            SessionDate = sessionDate,
            Status = (AttendanceStatus)entry.Status,
            Note = entry.Note,
            MarkedByUserId = currentUserId
        });

        await attendanceRepository.UpsertRangeAsync(records);

        foreach (var entry in dto.Entries)
            await studentStatisticService.RecordAttendanceOutcomeAsync(entry.StudentId, (AttendanceStatus)entry.Status);

        return Result<string>.Ok("Attendance recorded successfully");
    }

    public async Task<Result<List<GetAttendanceDto>>> GetJournalAsync(int groupId, int currentUserId, string currentUserRole, DateTime? from, DateTime? to)
    {
        var group = await groupRepository.GetByIdAsync(groupId);
        if (group == null)
            return Result<List<GetAttendanceDto>>.Fail("Group not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && group.InstructorId != currentUserId)
            return Result<List<GetAttendanceDto>>.Fail("You do not have access to this group", ErrorType.Forbidden);

        var query = await attendanceRepository.GetByGroupAsync(groupId);

        if (currentUserRole == Roles.Student)
        {
            var student = await studentRepository.GetByUserIdAsync(currentUserId);
            if (student == null || !group.Enrollments.Any(e => e.StudentId == student.Id))
                return Result<List<GetAttendanceDto>>.Fail("You do not have access to this group", ErrorType.Forbidden);

            query = query.Where(a => a.StudentId == student.Id);
        }

        if (from.HasValue)
        {
            var fromUtc = DateTimeHelper.EnsureUtc(from.Value.Date);
            query = query.Where(a => a.SessionDate >= fromUtc);
        }

        if (to.HasValue)
        {
            var toUtc = DateTimeHelper.EnsureUtc(to.Value.Date);
            query = query.Where(a => a.SessionDate <= toUtc);
        }

        var records = await query
            .OrderByDescending(a => a.SessionDate)
            .Select(a => new GetAttendanceDto
            {
                Id = a.Id,
                StudentId = a.StudentId,
                StudentName = a.Student.User.FullName,
                SessionDate = a.SessionDate,
                Status = a.Status.ToString(),
                Note = a.Note
            })
            .ToListAsync();

        return Result<List<GetAttendanceDto>>.Ok(records);
    }
}
