using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IReviewRepository
{
    Task<IQueryable<Review>> GetAllAsync();
    Task<Review?> GetByIdAsync(int id);
    Task AddAsync(Review review);
    Task UpdateAsync(Review review);
    Task DeleteAsync(Review review);
}