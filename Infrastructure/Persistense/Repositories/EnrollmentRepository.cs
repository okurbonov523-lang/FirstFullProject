using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class EnrollmentRepository(AppDbContext context) : IEnrollmentRepository
{
    public async Task<IQueryable<Enrollment>> GetAllAsync()
    {
        return context.Enrollments
            .Include(e => e.Course)
            .Include(e => e.Student).ThenInclude(s => s.User)
            .AsQueryable();
    }

    public async Task<Enrollment?> GetByIdAsync(int id)
    {
        return await context.Enrollments
            .Include(e => e.Course)
            .Include(e => e.Student).ThenInclude(s => s.User)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task AddAsync(Enrollment enrollment)
    {
        await context.Enrollments.AddAsync(enrollment);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Enrollment enrollment)
    {
        context.Enrollments.Update(enrollment);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Enrollment enrollment)
    {
        context.Enrollments.Remove(enrollment);
        await context.SaveChangesAsync();
    }
}