using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IStudentRepository
{
    Task<IQueryable<Student>> GetAllAsync();
    Task<Student?> GetByIdAsync(int id);
    Task<Student?> GetByUserIdAsync(int userId);
    Task AddAsync(Student student);
    Task UpdateAsync(Student student);
    Task DeleteAsync(Student student);
}