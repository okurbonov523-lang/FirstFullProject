namespace Application.DTOs.NotificationDto;

public class NotificationFilterDto
{
    public bool? OnlyUnread { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
