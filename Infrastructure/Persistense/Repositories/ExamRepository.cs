using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class ExamRepository(AppDbContext context) : IExamRepository
{
    public async Task<IQueryable<Exam>> GetByGroupAsync(int groupId)
    {
        return context.Exams
            .Where(e => e.GroupId == groupId)
            .AsQueryable();
    }

    public async Task<Exam?> GetByIdAsync(int id)
    {
        return await context.Exams
            .Include(e => e.Group)
                .ThenInclude(g => g.Enrollments)
            .Include(e => e.Results)
                .ThenInclude(r => r.Student)
                    .ThenInclude(s => s.User)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task AddAsync(Exam exam)
    {
        await context.Exams.AddAsync(exam);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Exam exam)
    {
        context.Exams.Remove(exam);
        await context.SaveChangesAsync();
    }

    public async Task<List<ExamResult>> GetResultsAsync(int examId)
    {
        return await context.ExamResults
            .Include(r => r.Student).ThenInclude(s => s.User)
            .Where(r => r.ExamId == examId)
            .ToListAsync();
    }

    public async Task UpsertResultsAsync(int examId, IEnumerable<ExamResult> results)
    {
        var list = results.ToList();
        if (list.Count == 0)
            return;

        var existing = await context.ExamResults
            .Where(r => r.ExamId == examId)
            .ToDictionaryAsync(r => r.StudentId);

        foreach (var result in list)
        {
            if (existing.TryGetValue(result.StudentId, out var current))
            {
                current.Score = result.Score;
                current.InstructorComment = result.InstructorComment;
                current.GradedAt = DateTime.UtcNow;
            }
            else
            {
                await context.ExamResults.AddAsync(result);
            }
        }

        await context.SaveChangesAsync();
    }
}
