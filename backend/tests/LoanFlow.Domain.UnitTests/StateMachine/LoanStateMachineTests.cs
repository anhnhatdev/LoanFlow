using FluentAssertions;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.StateMachine;
using Xunit;

namespace LoanFlow.Domain.UnitTests.StateMachine;

public class LoanStateMachineTests
{
    [Theory]
    [InlineData(LoanStatus.Draft, LoanAction.Submit, LoanStatus.Submitted)]
    [InlineData(LoanStatus.Draft, LoanAction.Cancel, LoanStatus.Cancelled)]
    [InlineData(LoanStatus.Submitted, LoanAction.AssignReviewer, LoanStatus.UnderReview)]
    [InlineData(LoanStatus.Submitted, LoanAction.Cancel, LoanStatus.Cancelled)]
    [InlineData(LoanStatus.UnderReview, LoanAction.RequestMoreDocs, LoanStatus.PendingDocuments)]
    [InlineData(LoanStatus.UnderReview, LoanAction.ProposeApprove, LoanStatus.WaitingApproval)]
    [InlineData(LoanStatus.UnderReview, LoanAction.ProposeReject, LoanStatus.WaitingApproval)]
    [InlineData(LoanStatus.UnderReview, LoanAction.Cancel, LoanStatus.Cancelled)]
    [InlineData(LoanStatus.PendingDocuments, LoanAction.ResubmitDocs, LoanStatus.UnderReview)]
    [InlineData(LoanStatus.PendingDocuments, LoanAction.AutoCancel, LoanStatus.Cancelled)]
    [InlineData(LoanStatus.PendingDocuments, LoanAction.Cancel, LoanStatus.Cancelled)]
    [InlineData(LoanStatus.WaitingApproval, LoanAction.Approve, LoanStatus.Approved)]
    [InlineData(LoanStatus.WaitingApproval, LoanAction.Reject, LoanStatus.Rejected)]
    [InlineData(LoanStatus.WaitingApproval, LoanAction.Cancel, LoanStatus.Cancelled)]
    [InlineData(LoanStatus.Approved, LoanAction.Disburse, LoanStatus.Disbursed)]
    public void GetNextStatus_ShouldReturnCorrectStatus_ForValidTransitions(
        LoanStatus currentStatus, LoanAction action, LoanStatus expectedStatus)
    {
        // Act
        var nextStatus = LoanStateMachine.GetNextStatus(currentStatus, action);

        // Assert
        nextStatus.Should().Be(expectedStatus);
        LoanStateMachine.CanTransition(currentStatus, action).Should().BeTrue();
    }

    [Theory]
    [InlineData(LoanStatus.Draft, LoanAction.Approve)]
    [InlineData(LoanStatus.Draft, LoanAction.Disburse)]
    [InlineData(LoanStatus.Submitted, LoanAction.Approve)]
    [InlineData(LoanStatus.Submitted, LoanAction.Disburse)]
    [InlineData(LoanStatus.Rejected, LoanAction.Approve)]
    [InlineData(LoanStatus.Rejected, LoanAction.Submit)]
    [InlineData(LoanStatus.Disbursed, LoanAction.Cancel)]
    [InlineData(LoanStatus.Cancelled, LoanAction.Submit)]
    public void GetNextStatus_ShouldThrowInvalidStateTransitionException_ForInvalidTransitions(
        LoanStatus currentStatus, LoanAction action)
    {
        // Act
        var act = () => LoanStateMachine.GetNextStatus(currentStatus, action);

        // Assert
        act.Should().Throw<InvalidStateTransitionException>()
            .Where(e => e.FromState == currentStatus.ToString() && e.Action == action.ToString());

        LoanStateMachine.CanTransition(currentStatus, action).Should().BeFalse();
    }

    [Fact]
    public void GetAllowedActions_ShouldReturnCorrectActions_ForUnderReviewState()
    {
        // Act
        var actions = LoanStateMachine.GetAllowedActions(LoanStatus.UnderReview);

        // Assert
        actions.Should().BeEquivalentTo(new[]
        {
            LoanAction.RequestMoreDocs,
            LoanAction.ProposeApprove,
            LoanAction.ProposeReject,
            LoanAction.Cancel
        });
    }
}
