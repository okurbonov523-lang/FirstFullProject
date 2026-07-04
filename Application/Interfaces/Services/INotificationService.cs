using Application.Common;
using Application.DTOs.NotificationDto;
using Application.Results;
using Domain.Enums;

namespace Application.Interfaces.Services;

public interface INotificationService
{
    Task<PagedResult<GetNotificationDto>> GetMyAsync(int currentUserId, NotificationFilterDto filter);
    Task NotifyAsync(int userId, string title, string body, NotificationType type = NotificationType.Info);
    Task<Result<string>> MarkAsReadAsync(int id, int currentUserId);
    Task<Result<string>> MarkAllAsReadAsync(int currentUserId);
}
