using Application.Common;
using Application.DTOs.AttendanceDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface IAttendanceService
{
    Task<Result<string>> MarkAsync(int groupId, MarkAttendanceDto dto, int currentUserId, string currentUserRole);
    Task<Result<List<GetAttendanceDto>>> GetJournalAsync(int groupId, int currentUserId, string currentUserRole, DateTime? from, DateTime? to);
}
