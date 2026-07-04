using Application.Interfaces.Repository;
using Domain.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Persistense.Seed;

public static class Seeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        
        var adminEmail = "admin@gmail.com";
        var existingAdmin = await userRepository.GetByEmailAsync(adminEmail);

        if (existingAdmin == null)
        {
            var admin = new User
            {
                FullName = "Administrator",
                Email = adminEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123!"),
                Role = "Admin",
                PhoneNumber = "+992935375060",
                IsActive = true
            };

            await userRepository.AddAsync(admin);
            Console.WriteLine("Admin created: admin@gmail.com / Admin@123!");
        }

        await context.SaveChangesAsync();
    }
}