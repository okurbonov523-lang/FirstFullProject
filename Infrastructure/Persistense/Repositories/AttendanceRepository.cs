using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class AttendanceRepository(AppDbContext context) : IAttendanceRepository
{
    public async Task<IQueryable<AttendanceRecord>> GetByGroupAsync(int groupId)
    {
        return context.AttendanceRecords
            .Include(a => a.Student).ThenInclude(s => s.User)
            .Where(a => a.GroupId == groupId)
            .AsQueryable();
    }

    public async Task<List<AttendanceRecord>> GetByGroupAndDateAsync(int groupId, DateTime sessionDate)
    {
        return await context.AttendanceRecords
            .Where(a => a.GroupId == groupId && a.SessionDate == sessionDate)
            .ToListAsync();
    }

    public async Task UpsertRangeAsync(IEnumerable<AttendanceRecord> records)
    {
        var list = records.ToList();
        if (list.Count == 0)
            return;

        var groupId = list[0].GroupId;
        var sessionDate = list[0].SessionDate;

        var existing = await context.AttendanceRecords
            .Where(a => a.GroupId == groupId && a.SessionDate == sessionDate)
            .ToDictionaryAsync(a => a.StudentId);

        foreach (var record in list)
        {
            if (existing.TryGetValue(record.StudentId, out var current))
            {
                current.Status = record.Status;
                current.Note = record.Note;
                current.MarkedByUserId = record.MarkedByUserId;
                current.MarkedAt = DateTime.UtcNow;
            }
            else
            {
                await context.AttendanceRecords.AddAsync(record);
            }
        }

        await context.SaveChangesAsync();
    }
}
