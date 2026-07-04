using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class ReviewRepository(AppDbContext context) : IReviewRepository
{
    public async Task<IQueryable<Review>> GetAllAsync()
    {
        return context.Reviews
            .Include(r => r.Course)
            .Include(r => r.Student)
            .AsQueryable();
    }

    public async Task<Review?> GetByIdAsync(int id)
    {
        return await context.Reviews
            .Include(r => r.Course)
            .Include(r => r.Student)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task AddAsync(Review review)
    {
        await context.Reviews.AddAsync(review);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Review review)
    {
        context.Reviews.Update(review);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Review review)
    {
        context.Reviews.Remove(review);
        await context.SaveChangesAsync();
    }
}