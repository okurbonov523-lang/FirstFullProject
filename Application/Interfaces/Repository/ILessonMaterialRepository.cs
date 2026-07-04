using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface ILessonMaterialRepository
{
    Task<List<LessonMaterial>> GetByLessonAsync(int lessonId);
    Task<LessonMaterial?> GetByIdAsync(int id);
    Task AddAsync(LessonMaterial material);
    Task DeleteAsync(LessonMaterial material);
}
