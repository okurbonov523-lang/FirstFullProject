namespace Application.DTOs.CourseDto;

public class CourseFilterDto
{
    public string? SearchTerm { get; set; }
    public int? CategoryId { get; set; }
    public int? InstructorId { get; set; }
    public int? Level { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? IsPublished { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}