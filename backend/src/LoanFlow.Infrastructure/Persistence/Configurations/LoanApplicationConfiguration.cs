using LoanFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LoanFlow.Infrastructure.Persistence.Configurations;

public class LoanApplicationConfiguration : IEntityTypeConfiguration<LoanApplication>
{
    public void Configure(EntityTypeBuilder<LoanApplication> builder)
    {
        builder.ToTable("LoanApplications");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Amount)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(l => l.MonthlyIncome)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(l => l.Purpose)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(l => l.TermMonths)
            .IsRequired();

        builder.Property(l => l.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(l => l.ReviewerNotes)
            .HasMaxLength(2000);

        builder.Property(l => l.ApproverNotes)
            .HasMaxLength(2000);

        builder.Property(l => l.RejectionReason)
            .HasMaxLength(1000);

        builder.Property(l => l.AdditionalDocsRequestedNote)
            .HasMaxLength(1000);

        // Optimistic Concurrency Token
        builder.Property(l => l.RowVersion)
            .IsConcurrencyToken();

        // Foreign Key Relationships
        builder.HasOne(l => l.Customer)
            .WithMany()
            .HasForeignKey(l => l.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Reviewer)
            .WithMany()
            .HasForeignKey(l => l.ReviewerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Approver)
            .WithMany()
            .HasForeignKey(l => l.ApproverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(l => l.Documents)
            .WithOne(d => d.LoanApplication)
            .HasForeignKey(d => d.LoanApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(l => l.StatusHistories)
            .WithOne(h => h.LoanApplication)
            .HasForeignKey(h => h.LoanApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
