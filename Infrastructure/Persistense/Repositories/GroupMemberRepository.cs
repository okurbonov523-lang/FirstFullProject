using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class GroupMemberRepository(AppDbContext context) : IGroupMemberRepository
{
    public async Task<bool> IsMemberAsync(int courseGroupId, int userId)
    {
        return await context.GroupMembers
            .AnyAsync(m => m.CourseGroupId == courseGroupId && m.UserId == userId);
    }

    public async Task<List<GroupMember>> GetMembersAsync(int courseGroupId)
    {
        return await context.GroupMembers
            .Include(m => m.User)
            .Where(m => m.CourseGroupId == courseGroupId)
            .ToListAsync();
    }

    public async Task AddAsync(GroupMember member)
    {
        await context.GroupMembers.AddAsync(member);
        await context.SaveChangesAsync();
    }

    public async Task RemoveAsync(int courseGroupId, int userId)
    {
        await context.GroupMembers
            .Where(m => m.CourseGroupId == courseGroupId && m.UserId == userId)
            .ExecuteDeleteAsync();
    }
}
