namespace Application.DTOs.ChatDto;

public class SendGroupMessageDto
{
    public string? Text { get; set; }
    public int? ReplyToMessageId { get; set; }
}
