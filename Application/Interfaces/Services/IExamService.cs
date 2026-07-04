using Application.Common;
using Application.DTOs.ExamDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface IExamService
{
    Task<Result<List<GetExamDto>>> GetByGroupAsync(int groupId, int currentUserId, string currentUserRole);
    Task<Result<string>> CreateAsync(int groupId, CreateExamDto dto, int currentUserId, string currentUserRole);
    Task<Result<string>> DeleteAsync(int examId, int currentUserId, string currentUserRole);

    Task<Result<string>> GradeAsync(int examId, GradeExamDto dto, int currentUserId, string currentUserRole);
    Task<Result<List<GetExamResultDto>>> GetResultsAsync(int examId, int currentUserId, string currentUserRole);

    Task<Result<List<StudentWeeklySeriesDto>>> GetWeeklyAveragesAsync(int groupId, int currentUserId, string currentUserRole);
}
