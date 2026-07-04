using Application.Common;
using Application.DTOs.NotificationDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class NotificationService(INotificationRepository notificationRepository) : INotificationService
{
    public async Task<PagedResult<GetNotificationDto>> GetMyAsync(int currentUserId, NotificationFilterDto filter)
    {
        var query = await notificationRepository.GetByUserAsync(currentUserId);

        if (filter.OnlyUnread == true)
            query = query.Where(n => !n.IsRead);

        var totalCount = await query.CountAsync();

        var notifications = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(n => new GetNotificationDto
            {
                Id = n.Id,
                Title = n.Title,
                Body = n.Body,
                Type = n.Type.ToString(),
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync();

        return PagedResult<GetNotificationDto>.Ok(notifications, totalCount, filter.Page, filter.PageSize);
    }

    public async Task NotifyAsync(int userId, string title, string body, NotificationType type = NotificationType.Info)
    {
        await notificationRepository.AddAsync(new Notification
        {
            UserId = userId,
            Title = title,
            Body = body,
            Type = type
        });
    }

    public async Task<Result<string>> MarkAsReadAsync(int id, int currentUserId)
    {
        var notification = await notificationRepository.GetByIdAsync(id);
        if (notification == null)
            return Result<string>.Fail("Notification not found", ErrorType.NotFound);

        if (notification.UserId != currentUserId)
            return Result<string>.Fail("You can only manage your own notifications", ErrorType.Forbidden);

        notification.IsRead = true;
        await notificationRepository.UpdateAsync(notification);

        return Result<string>.Ok("Notification marked as read");
    }

    public async Task<Result<string>> MarkAllAsReadAsync(int currentUserId)
    {
        await notificationRepository.MarkAllAsReadAsync(currentUserId);
        return Result<string>.Ok("All notifications marked as read");
    }
}
