namespace Application.DTOs.StudentStatisticDto;

public class GetStudentStatisticDto
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public int LateCount { get; set; }
    public int MissedCount { get; set; }
    public int OnTimeAssignments { get; set; }
    public int LateAssignments { get; set; }
    public DateTime UpdatedAt { get; set; }
}
