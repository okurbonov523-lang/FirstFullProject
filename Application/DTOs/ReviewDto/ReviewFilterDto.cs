namespace Application.DTOs.ReviewDto;

public class ReviewFilterDto
{
    public int? CourseId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}