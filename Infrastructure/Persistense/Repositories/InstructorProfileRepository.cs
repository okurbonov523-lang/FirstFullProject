using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense.Repositories;

public class InstructorProfileRepository(AppDbContext context) : IInstructorProfileRepository
{
    public async Task<InstructorProfile?> GetByUserIdAsync(int userId)
    {
        return await context.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
    }

    public async Task AddAsync(InstructorProfile profile)
    {
        await context.InstructorProfiles.AddAsync(profile);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(InstructorProfile profile)
    {
        context.InstructorProfiles.Update(profile);
        await context.SaveChangesAsync();
    }
}
