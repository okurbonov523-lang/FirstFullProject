using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class PaymentRepository(AppDbContext context) : IPaymentRepository
{
    public async Task<IQueryable<Payment>> GetAllAsync()
    {
        return context.Payments
            .Include(p => p.Student).ThenInclude(s => s.User)
            .Include(p => p.Course)
            .AsQueryable();
    }

    public async Task<Payment?> GetByIdAsync(int id)
    {
        return await context.Payments
            .Include(p => p.Student).ThenInclude(s => s.User)
            .Include(p => p.Course)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task AddAsync(Payment payment)
    {
        await context.Payments.AddAsync(payment);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Payment payment)
    {
        context.Payments.Update(payment);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Payment payment)
    {
        context.Payments.Remove(payment);
        await context.SaveChangesAsync();
    }
}
