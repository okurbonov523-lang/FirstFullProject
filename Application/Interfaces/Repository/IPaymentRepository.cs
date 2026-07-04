using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IPaymentRepository
{
    Task<IQueryable<Payment>> GetAllAsync();
    Task<Payment?> GetByIdAsync(int id);
    Task AddAsync(Payment payment);
    Task UpdateAsync(Payment payment);
    Task DeleteAsync(Payment payment);
}
