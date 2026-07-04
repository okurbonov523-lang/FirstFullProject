using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface INotificationRepository
{
    Task<IQueryable<Notification>> GetByUserAsync(int userId);
    Task<Notification?> GetByIdAsync(int id);
    Task AddAsync(Notification notification);
    Task UpdateAsync(Notification notification);
    Task MarkAllAsReadAsync(int userId);
}
