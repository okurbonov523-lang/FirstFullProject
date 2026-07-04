namespace Application.DTOs.MentorMessageDto;

public class SendMentorMessageDto
{
    public int ReceiverUserId { get; set; }
    public string? Text { get; set; }
}
