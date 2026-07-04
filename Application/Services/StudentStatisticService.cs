using Application.Common;
using Application.DTOs.StudentStatisticDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

public class StudentStatisticService(
    IStudentStatisticRepository statisticRepository,
    IStudentRepository studentRepository) : IStudentStatisticService
{
    public async Task<Result<GetStudentStatisticDto>> GetByStudentIdAsync(int studentId, int currentUserId, string currentUserRole)
    {
        var student = await studentRepository.GetByIdAsync(studentId);
        if (student == null)
            return Result<GetStudentStatisticDto>.Fail("Student not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Student && student.UserId != currentUserId)
            return Result<GetStudentStatisticDto>.Fail("You can only view your own statistic", ErrorType.Forbidden);

        var statistic = await statisticRepository.GetByStudentIdAsync(studentId);
        return Result<GetStudentStatisticDto>.Ok(MapToDto(studentId, student.User.FullName, statistic));
    }

    public async Task<Result<GetStudentStatisticDto>> GetMyAsync(int currentUserId)
    {
        var student = await studentRepository.GetByUserIdAsync(currentUserId);
        if (student == null)
            return Result<GetStudentStatisticDto>.Fail("Student profile not found", ErrorType.NotFound);

        var statistic = await statisticRepository.GetByStudentIdAsync(student.Id);
        return Result<GetStudentStatisticDto>.Ok(MapToDto(student.Id, student.User.FullName, statistic));
    }

    public async Task RecordAttendanceOutcomeAsync(int studentId, AttendanceStatus status)
    {
        if (status != AttendanceStatus.Late && status != AttendanceStatus.Absent)
            return;

        var statistic = await GetOrCreateAsync(studentId);

        if (status == AttendanceStatus.Late)
            statistic.LateCount++;
        else
            statistic.MissedCount++;

        statistic.UpdatedAt = DateTime.UtcNow;
        await statisticRepository.UpdateAsync(statistic);
    }

    public async Task RecordAssignmentOutcomeAsync(int studentId, bool onTime)
    {
        var statistic = await GetOrCreateAsync(studentId);

        if (onTime)
            statistic.OnTimeAssignments++;
        else
            statistic.LateAssignments++;

        statistic.UpdatedAt = DateTime.UtcNow;
        await statisticRepository.UpdateAsync(statistic);
    }

    private async Task<StudentStatistic> GetOrCreateAsync(int studentId)
    {
        var existing = await statisticRepository.GetByStudentIdAsync(studentId);
        if (existing != null)
            return existing;

        var created = new StudentStatistic { StudentId = studentId };
        await statisticRepository.AddAsync(created);
        return created;
    }

    private static GetStudentStatisticDto MapToDto(int studentId, string studentName, StudentStatistic? statistic) => new()
    {
        StudentId = studentId,
        StudentName = studentName,
        LateCount = statistic?.LateCount ?? 0,
        MissedCount = statistic?.MissedCount ?? 0,
        OnTimeAssignments = statistic?.OnTimeAssignments ?? 0,
        LateAssignments = statistic?.LateAssignments ?? 0,
        UpdatedAt = statistic?.UpdatedAt ?? DateTime.MinValue
    };
}
