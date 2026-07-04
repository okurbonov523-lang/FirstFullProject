namespace Application.DTOs.EnrollmentDto;

public class EnrollmentFilterDto
{
    public int? CourseId { get; set; }
    public int? StudentId { get; set; }
    public string? Status { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}