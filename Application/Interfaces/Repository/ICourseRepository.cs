using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface ICourseRepository
{
    Task<IQueryable<Course>> GetAllAsync();
    Task<Course?> GetByIdAsync(int id);
    Task AddAsync(Course course);
    Task UpdateAsync(Course course);
    Task DeleteAsync(Course course);
}