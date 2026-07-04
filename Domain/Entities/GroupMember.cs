namespace Domain.Entities;

public class GroupMember
{
    public int Id { get; set; }

    public int CourseGroupId { get; set; }
    public CourseGroup CourseGroup { get; set; } = null!;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
