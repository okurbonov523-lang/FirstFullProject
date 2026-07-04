namespace Application.Interfaces.Repository;

using Domain.Entities;

public interface ILessonRepository
{
    Task<IQueryable<Lesson>> GetAllAsync();
    Task<Lesson?> GetByIdAsync(int id);
    Task AddAsync(Lesson lesson);
    Task UpdateAsync(Lesson lesson);
    Task DeleteAsync(Lesson lesson);
}