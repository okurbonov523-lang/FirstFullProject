using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class GroupRepository(AppDbContext context) : IGroupRepository
{
    public async Task<IQueryable<Group>> GetAllAsync()
    {
        return context.Groups
            .Include(g => g.Course)
            .Include(g => g.Instructor)
            .Include(g => g.Enrollments)
            .AsQueryable();
    }

    public async Task<Group?> GetByIdAsync(int id)
    {
        return await context.Groups
            .Include(g => g.Course)
            .Include(g => g.Instructor)
            .Include(g => g.Enrollments)
                .ThenInclude(e => e.Student)
                    .ThenInclude(s => s.User)
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    public async Task AddAsync(Group group)
    {
        await context.Groups.AddAsync(group);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Group group)
    {
        context.Groups.Update(group);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Group group)
    {
        context.Groups.Remove(group);
        await context.SaveChangesAsync();
    }
}
