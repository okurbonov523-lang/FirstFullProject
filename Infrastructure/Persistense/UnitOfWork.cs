using Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistense;

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public async Task ExecuteTransactionAsync(Func<Task> operation)
    {
        var strategy = context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            try
            {
                await operation();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }
}
