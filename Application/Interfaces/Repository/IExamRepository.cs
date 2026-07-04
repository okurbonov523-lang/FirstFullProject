using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IExamRepository
{
    Task<IQueryable<Exam>> GetByGroupAsync(int groupId);
    Task<Exam?> GetByIdAsync(int id);
    Task AddAsync(Exam exam);
    Task DeleteAsync(Exam exam);
    Task<List<ExamResult>> GetResultsAsync(int examId);
    Task UpsertResultsAsync(int examId, IEnumerable<ExamResult> results);
}
