using System.Security.Claims;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Common.Models;
using LoanFlow.Application.Features.Loans.Commands.CancelLoan;
using LoanFlow.Application.Features.Loans.Commands.CreateLoan;
using LoanFlow.Application.Features.Loans.Commands.SubmitLoan;
using LoanFlow.Application.Features.Loans.Commands.UploadDocument;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Application.Features.Loans.Queries.GetLoanById;
using LoanFlow.Application.Features.Loans.Queries.GetLoans;
using LoanFlow.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LoansController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IFileStorageService _fileStorageService;

    public LoansController(IMediator mediator, IFileStorageService fileStorageService)
    {
        _mediator = mediator;
        _fileStorageService = fileStorageService;
    }

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var userId) ? userId : Guid.Empty;
    }

    [HttpPost]
    [Authorize(Policy = "RequireCustomer")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateLoanRequest request)
    {
        var userId = GetCurrentUserId();
        var command = new CreateLoanCommand(userId, request.Amount, request.Purpose, request.TermMonths, request.MonthlyIncome);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Loan application created as draft."));
    }

    [HttpPost("{id:guid}/documents")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<LoanDocumentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadDocument(
        [FromRoute] Guid id,
        [FromForm] DocumentType documentType,
        IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(ApiResponse<object>.Fail("A valid file must be provided.", "FILE_REQUIRED"));
        }

        var userId = GetCurrentUserId();
        await using var stream = file.OpenReadStream();

        var command = new UploadDocumentCommand(
            id,
            userId,
            documentType,
            stream,
            file.FileName,
            file.ContentType);

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanDocumentDto>.Ok(result.Data!, "Document uploaded successfully."));
    }

    [HttpGet("{id:guid}/documents/{documentId:guid}/download")]
    public async Task<IActionResult> DownloadDocument([FromRoute] Guid id, [FromRoute] Guid documentId)
    {
        var userId = GetCurrentUserId();
        var detailResult = await _mediator.Send(new GetLoanByIdQuery(id, userId));
        if (!detailResult.IsSuccess)
        {
            return NotFound(ApiResponse<object>.Fail(detailResult.ErrorMessage!, detailResult.ErrorCode));
        }

        var doc = detailResult.Data?.Documents.FirstOrDefault(d => d.Id == documentId);
        if (doc == null)
        {
            return NotFound(ApiResponse<object>.Fail("Document not found.", "DOCUMENT_NOT_FOUND"));
        }

        var stream = await _fileStorageService.GetFileStreamAsync(doc.FilePath);
        if (stream == null)
        {
            return NotFound(ApiResponse<object>.Fail("Document file not found on disk.", "FILE_NOT_FOUND"));
        }

        return File(stream, doc.ContentType, doc.FileName);
    }

    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Submit([FromRoute] Guid id)
    {
        var userId = GetCurrentUserId();
        var result = await _mediator.Send(new SubmitLoanCommand(id, userId));

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Loan application submitted successfully."));
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<LoanApplicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Cancel([FromRoute] Guid id, [FromBody] CancelLoanRequest? request)
    {
        var userId = GetCurrentUserId();
        var result = await _mediator.Send(new CancelLoanCommand(id, userId, request?.Reason));

        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanApplicationDto>.Ok(result.Data!, "Loan application cancelled."));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PaginatedList<LoanApplicationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetList(
        [FromQuery] LoanStatus? status,
        [FromQuery] decimal? minAmount,
        [FromQuery] decimal? maxAmount,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? searchTerm,
        [FromQuery] string? sortBy,
        [FromQuery] bool sortDescending = true,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10)
    {
        var userId = GetCurrentUserId();
        var query = new GetLoansQuery(
            userId,
            status,
            minAmount,
            maxAmount,
            fromDate,
            toDate,
            searchTerm,
            sortBy,
            sortDescending,
            pageIndex,
            pageSize);

        var result = await _mediator.Send(query);
        return Ok(ApiResponse<PaginatedList<LoanApplicationDto>>.Ok(result.Data!, "Loan applications retrieved successfully."));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<LoanDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([FromRoute] Guid id)
    {
        var userId = GetCurrentUserId();
        var result = await _mediator.Send(new GetLoanByIdQuery(id, userId));

        if (!result.IsSuccess)
        {
            return NotFound(ApiResponse<object>.Fail(result.ErrorMessage!, result.ErrorCode));
        }

        return Ok(ApiResponse<LoanDetailDto>.Ok(result.Data!, "Loan details retrieved successfully."));
    }
}

public record CreateLoanRequest(decimal Amount, string Purpose, int TermMonths, decimal MonthlyIncome);
public record CancelLoanRequest(string? Reason);
