using Application.DTOs.StudentStatisticDto;
using Application.Results;
using Domain.Enums;

namespace Application.Interfaces.Services;

public interface IStudentStatisticService
{
    Task<Result<GetStudentStatisticDto>> GetByStudentIdAsync(int studentId, int currentUserId, string currentUserRole);
    Task<Result<GetStudentStatisticDto>> GetMyAsync(int currentUserId);
    Task RecordAttendanceOutcomeAsync(int studentId, AttendanceStatus status);
    Task RecordAssignmentOutcomeAsync(int studentId, bool onTime);
}
