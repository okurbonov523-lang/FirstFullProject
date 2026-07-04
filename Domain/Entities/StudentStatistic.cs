namespace Domain.Entities;

public class StudentStatistic
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int LateCount { get; set; }
    public int MissedCount { get; set; }
    public int OnTimeAssignments { get; set; }
    public int LateAssignments { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
