namespace Application.DTOs.GroupDto;

public class CreateGroupDto
{
    public string Name { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public int InstructorId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}
