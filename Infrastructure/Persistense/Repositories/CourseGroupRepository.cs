using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class CourseGroupRepository(AppDbContext context) : ICourseGroupRepository
{
    public async Task<IQueryable<CourseGroup>> GetAllAsync()
    {
        return context.CourseGroups
            .Include(g => g.Course)
            .AsQueryable();
    }

    public async Task<CourseGroup?> GetByIdAsync(int id)
    {
        return await context.CourseGroups
            .Include(g => g.Course)
            .Include(g => g.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    public async Task<List<CourseGroup>> GetByCourseAsync(int courseId)
    {
        return await context.CourseGroups
            .Where(g => g.CourseId == courseId)
            .ToListAsync();
    }

    public async Task<CourseGroup?> GetByCourseAndTypeAsync(int courseId, bool isMentorGroup)
    {
        return await context.CourseGroups
            .FirstOrDefaultAsync(g => g.CourseId == courseId && g.IsMentorGroup == isMentorGroup);
    }

    public async Task<List<CourseGroup>> GetMyGroupsAsync(int userId)
    {
        return await context.CourseGroups
            .Include(g => g.Course)
            .Where(g => g.Members.Any(m => m.UserId == userId))
            .ToListAsync();
    }

    public async Task AddAsync(CourseGroup group)
    {
        await context.CourseGroups.AddAsync(group);
        await context.SaveChangesAsync();
    }
}
