using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class GroupMessageRepository(AppDbContext context) : IGroupMessageRepository
{
    public async Task<List<GroupMessage>> GetPageAsync(int courseGroupId, int page, int pageSize)
    {
        var messages = await context.GroupMessages
            .Include(m => m.Sender)
            .Include(m => m.ReplyToMessage)
                .ThenInclude(r => r!.Sender)
            .Where(m => m.CourseGroupId == courseGroupId)
            .OrderByDescending(m => m.SentAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        messages.Reverse();
        return messages;
    }

    public async Task<int> CountAsync(int courseGroupId)
    {
        return await context.GroupMessages.CountAsync(m => m.CourseGroupId == courseGroupId);
    }

    public async Task<GroupMessage?> GetByIdAsync(int id)
    {
        return await context.GroupMessages.FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<GroupMessage?> GetLastMessageAsync(int courseGroupId)
    {
        return await context.GroupMessages
            .Where(m => m.CourseGroupId == courseGroupId)
            .OrderByDescending(m => m.SentAt)
            .FirstOrDefaultAsync();
    }

    public async Task AddAsync(GroupMessage message)
    {
        await context.GroupMessages.AddAsync(message);
        await context.SaveChangesAsync();
    }
}
