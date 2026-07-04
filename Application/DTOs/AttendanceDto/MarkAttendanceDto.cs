namespace Application.DTOs.AttendanceDto;

public class MarkAttendanceDto
{
    public DateTime SessionDate { get; set; }
    public List<AttendanceEntryDto> Entries { get; set; } = [];
}
