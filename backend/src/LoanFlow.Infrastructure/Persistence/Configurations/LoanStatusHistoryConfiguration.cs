using LoanFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LoanFlow.Infrastructure.Persistence.Configurations;

public class LoanStatusHistoryConfiguration : IEntityTypeConfiguration<LoanStatusHistory>
{
    public void Configure(EntityTypeBuilder<LoanStatusHistory> builder)
    {
        builder.ToTable("LoanStatusHistories");

        builder.HasKey(h => h.Id);

        builder.Property(h => h.FromStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(h => h.ToStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(h => h.Action)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(h => h.ChangedByActor)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(h => h.Note)
            .HasMaxLength(2000);

        builder.Property(h => h.ChangedAtUtc)
            .IsRequired();

        builder.HasOne(h => h.ChangedByUser)
            .WithMany()
            .HasForeignKey(h => h.ChangedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
