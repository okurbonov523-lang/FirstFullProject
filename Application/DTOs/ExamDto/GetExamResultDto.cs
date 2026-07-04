namespace Application.DTOs.ExamDto;

public class GetExamResultDto
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public string? InstructorComment { get; set; }
    public DateTime GradedAt { get; set; }
}
