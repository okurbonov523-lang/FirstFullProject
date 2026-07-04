namespace Application.DTOs.ChatDto;

public class GetGroupMessageDto
{
    public int Id { get; set; }
    public int CourseGroupId { get; set; }
    public int SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string? SenderAvatarUrl { get; set; }
    public string? Text { get; set; }
    public string? FileUrl { get; set; }
    public string? FileName { get; set; }
    public DateTime SentAt { get; set; }
    public bool IsMine { get; set; }

    public int? ReplyToMessageId { get; set; }
    public string? ReplyToSenderName { get; set; }
    public string? ReplyToText { get; set; }
}
