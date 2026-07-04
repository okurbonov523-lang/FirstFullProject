using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class LessonMaterialRepository(AppDbContext context) : ILessonMaterialRepository
{
    public async Task<List<LessonMaterial>> GetByLessonAsync(int lessonId)
    {
        return await context.LessonMaterials
            .Where(m => m.LessonId == lessonId)
            .OrderByDescending(m => m.UploadedAt)
            .ToListAsync();
    }

    public async Task<LessonMaterial?> GetByIdAsync(int id)
    {
        return await context.LessonMaterials
            .Include(m => m.Lesson).ThenInclude(l => l.Course)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task AddAsync(LessonMaterial material)
    {
        await context.LessonMaterials.AddAsync(material);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(LessonMaterial material)
    {
        context.LessonMaterials.Remove(material);
        await context.SaveChangesAsync();
    }
}
