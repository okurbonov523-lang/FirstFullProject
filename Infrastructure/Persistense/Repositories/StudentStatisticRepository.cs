using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class StudentStatisticRepository(AppDbContext context) : IStudentStatisticRepository
{
    public async Task<StudentStatistic?> GetByStudentIdAsync(int studentId)
    {
        return await context.StudentStatistics.FirstOrDefaultAsync(s => s.StudentId == studentId);
    }

    public async Task AddAsync(StudentStatistic statistic)
    {
        await context.StudentStatistics.AddAsync(statistic);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(StudentStatistic statistic)
    {
        context.StudentStatistics.Update(statistic);
        await context.SaveChangesAsync();
    }
}
