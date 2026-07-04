using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
    
namespace Infrastructure.Persistense.Repositories;

public class StudentRepository(AppDbContext context) : IStudentRepository
{
    public async Task<IQueryable<Student>> GetAllAsync()
    {
        return context.Students
            .Include(s => s.User)
            .AsQueryable();
    }

    public async Task<Student?> GetByIdAsync(int id)
    {
        return await context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<Student?> GetByUserIdAsync(int userId)
    {
        return await context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId);
    }

    public async Task AddAsync(Student student)
    {
        await context.Students.AddAsync(student);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Student student)
    {
        context.Students.Update(student);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Student student)
    {
        context.Students.Remove(student);
        await context.SaveChangesAsync();
    }
}