using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IMentorDirectMessageRepository
{
    Task<List<MentorDirectMessage>> GetThreadAsync(int mentorId, int studentId, int page, int pageSize);
    Task<int> CountThreadAsync(int mentorId, int studentId);
    Task<List<MentorDirectMessage>> GetMyConversationsAsync(int userId);
    Task AddAsync(MentorDirectMessage message);
    Task MarkThreadAsReadAsync(int mentorId, int studentId, int readerUserId);
}
