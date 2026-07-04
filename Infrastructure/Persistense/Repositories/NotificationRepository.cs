using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class NotificationRepository(AppDbContext context) : INotificationRepository
{
    public async Task<IQueryable<Notification>> GetByUserAsync(int userId)
    {
        return context.Notifications
            .Where(n => n.UserId == userId)
            .AsQueryable();
    }

    public async Task<Notification?> GetByIdAsync(int id)
    {
        return await context.Notifications.FindAsync(id);
    }

    public async Task AddAsync(Notification notification)
    {
        await context.Notifications.AddAsync(notification);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Notification notification)
    {
        context.Notifications.Update(notification);
        await context.SaveChangesAsync();
    }

    public async Task MarkAllAsReadAsync(int userId)
    {
        await context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }
}
