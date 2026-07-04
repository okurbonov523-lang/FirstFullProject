namespace Domain.Entities;

public class Lesson
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string VideoUrl { get; set; } = string.Empty;
    public string? Content { get; set; }
    public int Order { get; set; }
    public int DurationMinutes { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<LessonMaterial> Materials { get; set; } = new List<LessonMaterial>();
}