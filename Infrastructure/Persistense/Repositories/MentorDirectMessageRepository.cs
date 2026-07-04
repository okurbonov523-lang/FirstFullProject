using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class MentorDirectMessageRepository(AppDbContext context) : IMentorDirectMessageRepository
{
    public async Task<List<MentorDirectMessage>> GetThreadAsync(int mentorId, int studentId, int page, int pageSize)
    {
        var messages = await context.MentorDirectMessages
            .Where(m => m.MentorId == mentorId && m.StudentId == studentId)
            .OrderByDescending(m => m.SentAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        messages.Reverse();
        return messages;
    }

    public async Task<int> CountThreadAsync(int mentorId, int studentId)
    {
        return await context.MentorDirectMessages
            .CountAsync(m => m.MentorId == mentorId && m.StudentId == studentId);
    }

    public async Task<List<MentorDirectMessage>> GetMyConversationsAsync(int userId)
    {
        return await context.MentorDirectMessages
            .Include(m => m.Mentor)
            .Include(m => m.Student)
            .Where(m => m.MentorId == userId || m.StudentId == userId)
            .OrderByDescending(m => m.SentAt)
            .ToListAsync();
    }

    public async Task AddAsync(MentorDirectMessage message)
    {
        await context.MentorDirectMessages.AddAsync(message);
        await context.SaveChangesAsync();
    }

    public async Task MarkThreadAsReadAsync(int mentorId, int studentId, int readerUserId)
    {
        var otherPartyId = readerUserId == mentorId ? studentId : mentorId;

        await context.MentorDirectMessages
            .Where(m => m.MentorId == mentorId && m.StudentId == studentId
                        && !m.IsRead && m.SenderId == otherPartyId)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));
    }
}
