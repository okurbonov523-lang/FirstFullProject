namespace Application.DTOs.CourseDto;

public class CreateCourseDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Level { get; set; }           
    public int InstructorId { get; set; }
    public int CategoryId { get; set; }
}