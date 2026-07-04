using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistense.Configurations;

public class MentorDirectMessageConfiguration : IEntityTypeConfiguration<MentorDirectMessage>
{
    public void Configure(EntityTypeBuilder<MentorDirectMessage> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Text).HasMaxLength(4000);
        builder.Property(m => m.FileUrl).HasMaxLength(500);

        builder.HasOne(m => m.Mentor)
            .WithMany(u => u.MentorMessagesSent)
            .HasForeignKey(m => m.MentorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Student)
            .WithMany(u => u.MentorMessagesReceived)
            .HasForeignKey(m => m.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.MentorId, m.StudentId, m.SentAt });
    }
}
