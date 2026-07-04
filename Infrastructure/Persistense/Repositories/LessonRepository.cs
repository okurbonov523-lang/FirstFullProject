using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class LessonRepository(AppDbContext context) : ILessonRepository
{
    public async Task<IQueryable<Lesson>> GetAllAsync()
    {
        return context.Lessons
            .Include(l => l.Course)
            .AsQueryable();
    }

    public async Task<Lesson?> GetByIdAsync(int id)
    {
        return await context.Lessons
            .Include(l => l.Course)
            .FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task AddAsync(Lesson lesson)
    {
        await context.Lessons.AddAsync(lesson);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Lesson lesson)
    {
        context.Lessons.Update(lesson);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Lesson lesson)
    {
        context.Lessons.Remove(lesson);
        await context.SaveChangesAsync();
    }
}