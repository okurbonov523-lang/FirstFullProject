using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IGroupRepository
{
    Task<IQueryable<Group>> GetAllAsync();
    Task<Group?> GetByIdAsync(int id);
    Task AddAsync(Group group);
    Task UpdateAsync(Group group);
    Task DeleteAsync(Group group);
}
