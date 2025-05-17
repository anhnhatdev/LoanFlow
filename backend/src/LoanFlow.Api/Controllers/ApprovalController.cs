using System.Security.Claims;
using LoanFlow.Application.Common.Models;
using LoanFlow.Application.Features.Approval.Commands.ApproveLoan;
using LoanFlow.Application.Features.Approval.Commands.DisburseLoan;
using LoanFlow.Application.Features.Approval.Commands.RejectLoan;
using LoanFlow.Application.Features.Approval.Queries.GetApprovalQueue;
using LoanFlow.Application.Features.Loans.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ApprovalController : ControllerBase
{
    private readonly IMediator _mediator;

    public ApprovalController(IMediator mediator)
    {
        _mediator = mediator;
    }

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var userId) ? userId : Guid.Empty;
    }

    [HttpGet("queue")]
    [Authorize(Policy = "RequireStaff")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedList<ApprovalQueueItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetApprovalQueue(
        [FromQuery] bool hideConflicts = false,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10)
    {
        var currentUserId = GetCurrentUserId();
        var query = new GetApprovalQueueQuery(currentUserId, hideConflicts, pageIndex, pageSize);
        var result = await _mediator.Send(query);

        return Ok(ApiResponse<PaginatedList<ApprovalQueueItemDto>>.Ok(result.Data!, "Approval queue retrieved successfully."));
    }

    [HttpPost("loans/{id:guid}/approve")]
    [Authorize(Policy = "RequireApprover")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ApproveLoan([FromRoute] Guid id, [FromBody] ApproveLoanRequest? request)
    {
        var currentUserId = GetCurrentUserId();
        var command = new ApproveLoanCommand(id, currentUserId, request?.ApprovalNotes);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Loan application approved successfully."));
    }

    [HttpPost("loans/{id:guid}/reject")]
    [Authorize(Policy = "RequireApprover")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RejectLoan([FromRoute] Guid id, [FromBody] RejectLoanRequest request)
    {
        var currentUserId = GetCurrentUserId();
        var command = new RejectLoanCommand(id, currentUserId, request.RejectionReason, request.Notes);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Loan application rejected."));
    }

    [HttpPost("loans/{id:guid}/disburse")]
    [Authorize(Policy = "RequireApprover")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DisburseLoan([FromRoute] Guid id, [FromBody] DisburseLoanRequest? request)
    {
        var currentUserId = GetCurrentUserId();
        var command = new DisburseLoanCommand(id, currentUserId, request?.DisbursementReference);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Loan funds successfully disbursed."));
    }
}

public record ApproveLoanRequest(string? ApprovalNotes);
public record RejectLoanRequest(string RejectionReason, string? Notes);
public record DisburseLoanRequest(string? DisbursementReference);
