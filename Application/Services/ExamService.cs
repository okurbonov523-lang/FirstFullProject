using Application.Common;
using Application.DTOs.ExamDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class ExamService(
    IExamRepository examRepository,
    IGroupRepository groupRepository,
    IStudentRepository studentRepository,
    INotificationService notificationService) : IExamService
{
    public async Task<Result<List<GetExamDto>>> GetByGroupAsync(int groupId, int currentUserId, string currentUserRole)
    {
        var group = await groupRepository.GetByIdAsync(groupId);
        if (group == null)
            return Result<List<GetExamDto>>.Fail("Group not found", ErrorType.NotFound);

        var access = await CheckGroupAccessAsync(group, currentUserId, currentUserRole);
        if (access != null)
            return Result<List<GetExamDto>>.Fail(access, ErrorType.Forbidden);

        var query = await examRepository.GetByGroupAsync(groupId);
        var exams = await query
            .OrderBy(e => e.WeekNumber)
            .Select(e => new GetExamDto
            {
                Id = e.Id,
                GroupId = e.GroupId,
                WeekNumber = e.WeekNumber,
                Date = e.Date,
                Title = e.Title,
                MaxScore = e.MaxScore
            })
            .ToListAsync();

        return Result<List<GetExamDto>>.Ok(exams);
    }

    public async Task<Result<string>> CreateAsync(int groupId, CreateExamDto dto, int currentUserId, string currentUserRole)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return Result<string>.Fail("Title is required", ErrorType.Validation);

        if (dto.WeekNumber <= 0)
            return Result<string>.Fail("WeekNumber must be positive", ErrorType.Validation);

        if (dto.MaxScore <= 0)
            return Result<string>.Fail("MaxScore must be positive", ErrorType.Validation);

        var group = await groupRepository.GetByIdAsync(groupId);
        if (group == null)
            return Result<string>.Fail("Group not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && group.InstructorId != currentUserId)
            return Result<string>.Fail("You can only create exams for your own groups", ErrorType.Forbidden);

        var exam = new Exam
        {
            GroupId = groupId,
            WeekNumber = dto.WeekNumber,
            Date = DateTimeHelper.EnsureUtc(dto.Date),
            Title = dto.Title,
            MaxScore = dto.MaxScore
        };

        await examRepository.AddAsync(exam);
        return Result<string>.Ok("Exam created successfully");
    }

    public async Task<Result<string>> DeleteAsync(int examId, int currentUserId, string currentUserRole)
    {
        var exam = await examRepository.GetByIdAsync(examId);
        if (exam == null)
            return Result<string>.Fail("Exam not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && exam.Group.InstructorId != currentUserId)
            return Result<string>.Fail("You can only delete exams of your own groups", ErrorType.Forbidden);

        await examRepository.DeleteAsync(exam);
        return Result<string>.Ok("Exam deleted successfully");
    }

    public async Task<Result<string>> GradeAsync(int examId, GradeExamDto dto, int currentUserId, string currentUserRole)
    {
        var exam = await examRepository.GetByIdAsync(examId);
        if (exam == null)
            return Result<string>.Fail("Exam not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && exam.Group.InstructorId != currentUserId)
            return Result<string>.Fail("You can only grade exams of your own groups", ErrorType.Forbidden);

        if (dto.Grades.Count == 0)
            return Result<string>.Fail("At least one grade entry is required", ErrorType.Validation);

        var groupStudentIds = exam.Group.Enrollments.Select(e => e.StudentId).ToHashSet();

        foreach (var grade in dto.Grades)
        {
            if (!groupStudentIds.Contains(grade.StudentId))
                return Result<string>.Fail($"Student {grade.StudentId} is not a member of this group", ErrorType.Validation);

            if (grade.Score < 0 || grade.Score > exam.MaxScore)
                return Result<string>.Fail($"Score must be between 0 and {exam.MaxScore}", ErrorType.Validation);
        }

        var results = dto.Grades.Select(g => new ExamResult
        {
            ExamId = examId,
            StudentId = g.StudentId,
            Score = g.Score,
            InstructorComment = g.InstructorComment
        });

        await examRepository.UpsertResultsAsync(examId, results);

        foreach (var grade in dto.Grades)
        {
            var student = await studentRepository.GetByIdAsync(grade.StudentId);
            if (student == null) continue;

            await notificationService.NotifyAsync(
                student.UserId,
                "New grade posted",
                $"You received {grade.Score.ToString(System.Globalization.CultureInfo.InvariantCulture)}/{exam.MaxScore.ToString(System.Globalization.CultureInfo.InvariantCulture)} for \"{exam.Title}\".");
        }

        return Result<string>.Ok("Grades saved successfully");
    }

    public async Task<Result<List<GetExamResultDto>>> GetResultsAsync(int examId, int currentUserId, string currentUserRole)
    {
        var exam = await examRepository.GetByIdAsync(examId);
        if (exam == null)
            return Result<List<GetExamResultDto>>.Fail("Exam not found", ErrorType.NotFound);

        var access = await CheckGroupAccessAsync(exam.Group, currentUserId, currentUserRole);
        if (access != null)
            return Result<List<GetExamResultDto>>.Fail(access, ErrorType.Forbidden);

        var results = await examRepository.GetResultsAsync(examId);

        if (currentUserRole == Roles.Student)
        {
            var student = await studentRepository.GetByUserIdAsync(currentUserId);
            results = results.Where(r => student != null && r.StudentId == student.Id).ToList();
        }

        var dtos = results.Select(r => new GetExamResultDto
        {
            Id = r.Id,
            StudentId = r.StudentId,
            StudentName = r.Student.User.FullName,
            Score = r.Score,
            InstructorComment = r.InstructorComment,
            GradedAt = r.GradedAt
        }).ToList();

        return Result<List<GetExamResultDto>>.Ok(dtos);
    }

    public async Task<Result<List<StudentWeeklySeriesDto>>> GetWeeklyAveragesAsync(int groupId, int currentUserId, string currentUserRole)
    {
        var group = await groupRepository.GetByIdAsync(groupId);
        if (group == null)
            return Result<List<StudentWeeklySeriesDto>>.Fail("Group not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && group.InstructorId != currentUserId)
            return Result<List<StudentWeeklySeriesDto>>.Fail("You can only view analytics for your own groups", ErrorType.Forbidden);

        if (currentUserRole == Roles.Student)
            return Result<List<StudentWeeklySeriesDto>>.Fail("Students cannot access group-wide analytics", ErrorType.Forbidden);

        var examQuery = await examRepository.GetByGroupAsync(groupId);
        var exams = await examQuery.ToListAsync();
        var examIds = exams.Select(e => e.Id).ToHashSet();

        var allResults = new List<ExamResult>();
        foreach (var exam in exams)
            allResults.AddRange(await examRepository.GetResultsAsync(exam.Id));

        var examById = exams.ToDictionary(e => e.Id);

        var series = group.Enrollments
            .Select(e => e.Student)
            .DistinctBy(s => s.Id)
            .Select(student =>
            {
                var studentResults = allResults.Where(r => r.StudentId == student.Id && examIds.Contains(r.ExamId));

                var points = studentResults
                    .GroupBy(r => examById[r.ExamId].WeekNumber)
                    .Select(g => new WeeklyPointDto
                    {
                        WeekNumber = g.Key,
                        AverageScore = Math.Round(
                            g.Average(r => r.Score / examById[r.ExamId].MaxScore * 100), 2)
                    })
                    .OrderBy(p => p.WeekNumber)
                    .ToList();

                return new StudentWeeklySeriesDto
                {
                    StudentId = student.Id,
                    StudentName = student.User.FullName,
                    Points = points
                };
            })
            .ToList();

        return Result<List<StudentWeeklySeriesDto>>.Ok(series);
    }

    private async Task<string?> CheckGroupAccessAsync(Group group, int currentUserId, string currentUserRole)
    {
        if (currentUserRole == Roles.Admin)
            return null;

        if (currentUserRole == Roles.Instructor)
            return group.InstructorId == currentUserId ? null : "You do not have access to this group";

        if (currentUserRole == Roles.Student)
        {
            var student = await studentRepository.GetByUserIdAsync(currentUserId);
            return student != null && group.Enrollments.Any(e => e.StudentId == student.Id)
                ? null
                : "You do not have access to this group";
        }

        return "Access denied";
    }
}
