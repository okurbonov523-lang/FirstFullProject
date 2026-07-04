using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IAttendanceRepository
{
    Task<IQueryable<AttendanceRecord>> GetByGroupAsync(int groupId);
    Task<List<AttendanceRecord>> GetByGroupAndDateAsync(int groupId, DateTime sessionDate);
    Task UpsertRangeAsync(IEnumerable<AttendanceRecord> records);
}
