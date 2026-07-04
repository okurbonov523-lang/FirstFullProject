using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IStudentStatisticRepository
{
    Task<StudentStatistic?> GetByStudentIdAsync(int studentId);
    Task AddAsync(StudentStatistic statistic);
    Task UpdateAsync(StudentStatistic statistic);
}
