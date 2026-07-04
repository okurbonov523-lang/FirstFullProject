namespace Application.DTOs.ExamDto;

public class StudentWeeklySeriesDto
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public List<WeeklyPointDto> Points { get; set; } = [];
}
