namespace Application.DTOs.AttendanceDto;

public class AttendanceEntryDto
{
    public int StudentId { get; set; }
    public int Status { get; set; }
    public string? Note { get; set; }
}
