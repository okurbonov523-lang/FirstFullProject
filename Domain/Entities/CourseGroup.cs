namespace Domain.Entities;

public class CourseGroup
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsMentorGroup { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
    public ICollection<GroupMessage> Messages { get; set; } = new List<GroupMessage>();
}
