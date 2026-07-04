namespace Application.DTOs.GroupDto;

public class GroupFilterDto
{
    public int? CourseId { get; set; }
    public int? InstructorId { get; set; }
    public bool? IsActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
