namespace Application.DTOs.ExamDto;

public class GetExamDto
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public int WeekNumber { get; set; }
    public DateTime Date { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal MaxScore { get; set; }
}
