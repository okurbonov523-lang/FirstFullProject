namespace Application.DTOs.Dashboard;

public class TopCourseDto
{
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public decimal Price { get; set; }
    public string InstructorName { get; set; } = string.Empty;
    public int EnrollmentCount { get; set; }
    public int CompletedCount { get; set; }
    public double CompletionRate { get; set; }
    public double AverageRating { get; set; }
    public decimal Revenue { get; set; }
}