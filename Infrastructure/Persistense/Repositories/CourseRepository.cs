using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class CourseRepository(AppDbContext context) : ICourseRepository
{
    public async Task<IQueryable<Course>> GetAllAsync()
    {
        return context.Courses
            .Include(c => c.Category)
            .Include(c => c.Instructor)
            .AsQueryable();
    }

    public async Task<Course?> GetByIdAsync(int id)
    {
        return await context.Courses
            .Include(c => c.Category)
            .Include(c => c.Instructor)
            .Include(c => c.Enrollments)
            .Include(c => c.Reviews)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task AddAsync(Course course)
    {
        await context.Courses.AddAsync(course);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Course course)
    {
        context.Courses.Update(course);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Course course)
    {
        context.Courses.Remove(course);
        await context.SaveChangesAsync();
    }
}