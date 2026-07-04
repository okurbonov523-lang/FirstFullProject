using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IGroupMessageRepository
{
    Task<List<GroupMessage>> GetPageAsync(int courseGroupId, int page, int pageSize);
    Task<int> CountAsync(int courseGroupId);
    Task<GroupMessage?> GetByIdAsync(int id);
    Task<GroupMessage?> GetLastMessageAsync(int courseGroupId);
    Task AddAsync(GroupMessage message);
}
