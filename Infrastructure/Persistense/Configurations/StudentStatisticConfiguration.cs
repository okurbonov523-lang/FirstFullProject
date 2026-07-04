using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistense.Configurations;

public class StudentStatisticConfiguration : IEntityTypeConfiguration<StudentStatistic>
{
    public void Configure(EntityTypeBuilder<StudentStatistic> builder)
    {
        builder.HasKey(s => s.Id);

        builder.HasOne(s => s.Student)
            .WithOne(st => st.Statistic)
            .HasForeignKey<StudentStatistic>(s => s.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => s.StudentId).IsUnique();
    }
}
