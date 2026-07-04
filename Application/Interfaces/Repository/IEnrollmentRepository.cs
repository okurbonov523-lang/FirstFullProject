using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IEnrollmentRepository
{
    Task<IQueryable<Enrollment>> GetAllAsync();
    Task<Enrollment?> GetByIdAsync(int id);
    Task AddAsync(Enrollment enrollment);
    Task UpdateAsync(Enrollment enrollment);
    Task DeleteAsync(Enrollment enrollment);
}