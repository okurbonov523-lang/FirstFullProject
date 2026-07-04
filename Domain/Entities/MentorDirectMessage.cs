namespace Domain.Entities;

public class MentorDirectMessage
{
    public int Id { get; set; }

    public int MentorId { get; set; }
    public User Mentor { get; set; } = null!;

    public int StudentId { get; set; }
    public User Student { get; set; } = null!;

    // Not explicitly listed in the spec's field set, but required to tell a mentor-authored
    // message apart from a student-authored one in a two-party thread - without it neither
    // party's UI could tell who said what. Always equal to MentorId or StudentId.
    public int SenderId { get; set; }
    public User Sender { get; set; } = null!;

    public string? Text { get; set; }
    public string? FileUrl { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }
}
