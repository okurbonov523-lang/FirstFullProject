using Application.Interfaces.Repository;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class CourseParticipantRepository(AppDbContext context) : ICourseParticipantRepository
{
    public async Task<List<CourseParticipant>> GetByCourseAsync(int courseId)
    {
        return await context.CourseParticipants
            .Include(p => p.User)
            .Where(p => p.CourseId == courseId)
            .ToListAsync();
    }

    public async Task<bool> IsParticipantAsync(int courseId, int userId)
    {
        return await context.CourseParticipants
            .AnyAsync(p => p.CourseId == courseId && p.UserId == userId);
    }

    public async Task<CourseParticipant?> GetAsync(int courseId, int userId)
    {
        return await context.CourseParticipants
            .FirstOrDefaultAsync(p => p.CourseId == courseId && p.UserId == userId);
    }

    public async Task<bool> ShareAnyCourseAsync(int userId1, int userId2)
    {
        var coursesOfUser1 = context.CourseParticipants
            .Where(p => p.UserId == userId1)
            .Select(p => p.CourseId);

        return await context.CourseParticipants
            .Where(p => p.UserId == userId2)
            .AnyAsync(p => coursesOfUser1.Contains(p.CourseId));
    }

    public async Task<List<int>> GetPartnerUserIdsAsync(int userId, ParticipantRole partnerRole)
    {
        var myCourseIds = context.CourseParticipants
            .Where(p => p.UserId == userId)
            .Select(p => p.CourseId);

        return await context.CourseParticipants
            .Where(p => p.Role == partnerRole && p.UserId != userId && myCourseIds.Contains(p.CourseId))
            .Select(p => p.UserId)
            .Distinct()
            .ToListAsync();
    }

    public async Task AddAsync(CourseParticipant participant)
    {
        await context.CourseParticipants.AddAsync(participant);
        await context.SaveChangesAsync();
    }
}
