namespace Application.DTOs.MentorMessageDto;

public class GetMentorMessageDto
{
    public int Id { get; set; }
    public int MentorId { get; set; }
    public int StudentId { get; set; }
    public int SenderId { get; set; }
    public bool IsMine { get; set; }
    public string? Text { get; set; }
    public string? FileUrl { get; set; }
    public DateTime SentAt { get; set; }
    public bool IsRead { get; set; }
}
