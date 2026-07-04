namespace Domain.Entities;

public class ExamResult
{
    public int Id { get; set; }

    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public decimal Score { get; set; }
    public string? InstructorComment { get; set; }
    public DateTime GradedAt { get; set; } = DateTime.UtcNow;
}