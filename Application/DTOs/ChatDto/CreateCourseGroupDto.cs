namespace Application.DTOs.ChatDto;

public class CreateCourseGroupDto
{
    public int CourseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsMentorGroup { get; set; }
}
