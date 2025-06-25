using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Common.Models;
using LoanFlow.Application.Features.Admin.DTOs;
using LoanFlow.Application.Features.Admin.Queries.GetDashboardMetrics;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "RequireAdmin")]
public class AdminController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILoanFlowDbContext _context;

    public AdminController(IMediator mediator, ILoanFlowDbContext context)
    {
        _mediator = mediator;
        _context = context;
    }

    [HttpGet("metrics")]
    [ProducesResponseType(typeof(ApiResponse<AdminDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMetrics()
    {
        var result = await _mediator.Send(new GetDashboardMetricsQuery());
        return Ok(ApiResponse<AdminDashboardDto>.Ok(result.Data!, "System metrics loaded successfully."));
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<List<UserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers([FromQuery] UserRole? role)
    {
        var query = _context.Users.AsNoTracking();
        if (role.HasValue)
        {
            query = query.Where(u => u.Role == role.Value);
        }

        var users = await query
            .Select(u => new UserDto
            {
                Id = u.Id,
                Email = u.Email,
                FullName = u.FullName,
                PhoneNumber = u.PhoneNumber,
                Role = u.Role.ToString(),
                IsActive = u.IsActive,
                CreatedAtUtc = u.CreatedAtUtc
            })
            .ToListAsync();

        return Ok(ApiResponse<List<UserDto>>.Ok(users, "Users retrieved successfully."));
    }

    [HttpGet("audit-logs")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedList<LoanStatusHistoryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditLogs([FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 20)
    {
        var query = _context.LoanStatusHistories
            .AsNoTracking()
            .OrderByDescending(h => h.ChangedAtUtc)
            .Select(h => new LoanStatusHistoryDto
            {
                Id = h.Id,
                FromStatus = h.FromStatus.ToString(),
                ToStatus = h.ToStatus.ToString(),
                Action = h.Action.ToString(),
                ChangedByUserId = h.ChangedByUserId,
                ChangedByActor = h.ChangedByActor,
                ChangedAtUtc = h.ChangedAtUtc,
                Note = h.Note
            });

        var result = await PaginatedList<LoanStatusHistoryDto>.CreateAsync(query, pageIndex, pageSize);
        return Ok(ApiResponse<PaginatedList<LoanStatusHistoryDto>>.Ok(result, "Audit logs retrieved."));
    }
}

public class UserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
