namespace Domain.Entities;

public class GroupMessage
{
    public int Id { get; set; }

    public int CourseGroupId { get; set; }
    public CourseGroup CourseGroup { get; set; } = null!;

    public int SenderId { get; set; }
    public User Sender { get; set; } = null!;

    public string? Text { get; set; }
    public string? FileUrl { get; set; }
    public string? FileName { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public int? ReplyToMessageId { get; set; }
    public GroupMessage? ReplyToMessage { get; set; }
}
