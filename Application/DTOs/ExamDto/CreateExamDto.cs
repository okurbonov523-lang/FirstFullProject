namespace Application.DTOs.ExamDto;

public class CreateExamDto
{
    public int WeekNumber { get; set; }
    public DateTime Date { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal MaxScore { get; set; } = 100;
}
