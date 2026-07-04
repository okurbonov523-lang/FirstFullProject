using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IUserRepository
{
    Task<IQueryable<User>> GetAllAsync();
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task AddAsync(User user);
    Task UpdateAsync(User user);
    Task DeleteAsync(User user);
}