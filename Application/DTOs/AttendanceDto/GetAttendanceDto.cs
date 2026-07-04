namespace Application.DTOs.AttendanceDto;

public class GetAttendanceDto
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public DateTime SessionDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
}
