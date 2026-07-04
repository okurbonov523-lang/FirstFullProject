using Domain.Enums;

namespace Domain.Entities;

public class AttendanceRecord
{
    public int Id { get; set; }

    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public DateTime SessionDate { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Note { get; set; }

    public int MarkedByUserId { get; set; }
    public DateTime MarkedAt { get; set; } = DateTime.UtcNow;
}