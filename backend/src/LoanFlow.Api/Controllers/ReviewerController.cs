using System.Security.Claims;
using LoanFlow.Application.Common.Models;
using LoanFlow.Application.Features.Loans.Commands.ResubmitDocs;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Application.Features.Reviewer.Commands.AssignReviewer;
using LoanFlow.Application.Features.Reviewer.Commands.ProposeApprove;
using LoanFlow.Application.Features.Reviewer.Commands.ProposeReject;
using LoanFlow.Application.Features.Reviewer.Commands.RequestMoreDocs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReviewerController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReviewerController(IMediator mediator)
    {
        _mediator = mediator;
    }

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var userId) ? userId : Guid.Empty;
    }

    [HttpPost("loans/{id:guid}/assign")]
    [Authorize(Policy = "RequireAdmin")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AssignReviewer([FromRoute] Guid id, [FromBody] AssignReviewerRequest? request)
    {
        var currentUserId = GetCurrentUserId();
        var command = new AssignReviewerCommand(id, currentUserId, request?.ReviewerId);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Reviewer successfully assigned."));
    }

    [HttpPost("loans/{id:guid}/request-docs")]
    [Authorize(Policy = "RequireStaff")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestMoreDocs([FromRoute] Guid id, [FromBody] RequestMoreDocsRequest request)
    {
        var currentUserId = GetCurrentUserId();
        var command = new RequestMoreDocsCommand(id, currentUserId, request.RequestedDocumentsNote, request.GeneralRemarks);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Supplementary documents requested."));
    }

    [HttpPost("loans/{id:guid}/propose-approve")]
    [Authorize(Policy = "RequireStaff")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProposeApprove([FromRoute] Guid id, [FromBody] ProposeDecisionRequest request)
    {
        var currentUserId = GetCurrentUserId();
        var command = new ProposeApproveCommand(id, currentUserId, request.Remarks);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Approval proposed and forwarded to approver."));
    }

    [HttpPost("loans/{id:guid}/propose-reject")]
    [Authorize(Policy = "RequireStaff")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProposeReject([FromRoute] Guid id, [FromBody] ProposeDecisionRequest request)
    {
        var currentUserId = GetCurrentUserId();
        var command = new ProposeRejectCommand(id, currentUserId, request.Remarks);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Rejection proposed and forwarded to approver."));
    }

    [HttpPost("loans/{id:guid}/resubmit-docs")]
    [Authorize(Policy = "RequireCustomer")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResubmitDocs([FromRoute] Guid id, [FromBody] ResubmitDocsRequest? request)
    {
        var currentUserId = GetCurrentUserId();
        var command = new ResubmitDocsCommand(id, currentUserId, request?.Remarks);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Documents resubmitted for review."));
    }
}

public record AssignReviewerRequest(Guid? ReviewerId);
public record RequestMoreDocsRequest(string RequestedDocumentsNote, string? GeneralRemarks);
public record ProposeDecisionRequest(string Remarks);
public record ResubmitDocsRequest(string? Remarks);
