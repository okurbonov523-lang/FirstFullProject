using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IInstructorProfileRepository
{
    Task<InstructorProfile?> GetByUserIdAsync(int userId);
    Task AddAsync(InstructorProfile profile);
    Task UpdateAsync(InstructorProfile profile);
}
