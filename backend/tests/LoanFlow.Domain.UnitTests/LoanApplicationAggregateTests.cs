using FluentAssertions;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using Xunit;

namespace LoanFlow.Domain.UnitTests;

public class LoanApplicationAggregateTests
{
    [Fact]
    public void AddDocument_ShouldThrow_WhenExceedingMaxLimitOf10()
    {
        // Arrange
        var loan = new LoanApplication(Guid.NewGuid(), 50_000_000, "Home Renovation", 24, 15_000_000);

        for (int i = 0; i < 10; i++)
        {
            var doc = new LoanDocument(loan.Id, DocumentType.IdCard, $"file_{i}.pdf", $"path_{i}", "application/pdf", 1024);
            loan.AddDocument(doc);
        }

        loan.Documents.Should().HaveCount(10);

        // Act & Assert
        var doc11 = new LoanDocument(loan.Id, DocumentType.IncomeProof, "file_11.pdf", "path_11", "application/pdf", 1024);
        var act = () => loan.AddDocument(doc11);

        act.Should().Throw<DomainException>()
            .WithMessage("*cannot have more than 10 attached documents*");
    }

    [Fact]
    public void UpdateDraft_ShouldThrow_WhenStatusIsNotDraft()
    {
        // Arrange
        var loan = new LoanApplication(Guid.NewGuid(), 50_000_000, "Home Renovation", 24, 15_000_000);
        loan.SetStatus(LoanStatus.Submitted);

        // Act & Assert
        var act = () => loan.UpdateDraft(60_000_000, "Modified Purpose", 36, 18_000_000);

        act.Should().Throw<DomainException>()
            .WithMessage("*Only draft applications can be modified*");
    }

    [Fact]
    public void SetStatus_ShouldRecordSpecificTimestamps()
    {
        // Arrange
        var loan = new LoanApplication(Guid.NewGuid(), 50_000_000, "Home Renovation", 24, 15_000_000);

        // Act & Assert
        loan.SetStatus(LoanStatus.Submitted);
        loan.SubmittedAtUtc.Should().NotBeNull();

        loan.SetStatus(LoanStatus.Approved);
        loan.ApprovedAtUtc.Should().NotBeNull();

        loan.SetStatus(LoanStatus.Disbursed);
        loan.DisbursedAtUtc.Should().NotBeNull();

        loan.SetStatus(LoanStatus.Cancelled);
        loan.CancelledAtUtc.Should().NotBeNull();
    }
}
