namespace Application.DTOs.ExamDto;

public class GradeEntryDto
{
    public int StudentId { get; set; }
    public decimal Score { get; set; }
    public string? InstructorComment { get; set; }
}
