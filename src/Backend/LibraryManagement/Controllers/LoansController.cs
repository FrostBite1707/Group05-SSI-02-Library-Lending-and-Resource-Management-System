using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("loans")]
[Authorize]
public class LoansController : ControllerBase
{
    private readonly ICirculationService _circulation;

    public LoansController(ICirculationService circulation)
    {
        _circulation = circulation;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<LoanResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<LoanResponse>>> Search(
        [FromQuery] LoanSearchRequest request,
        CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.SearchLoansAsync(request, scopedReaderId, ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(LoanResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<LoanResponse>> GetById(long id, CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.GetLoanAsync(id, scopedReaderId, ct));
    }

    [HttpPost]
    [Authorize(Roles = "LIBRARIAN,ADMINISTRATOR")]
    [ProducesResponseType(typeof(LoanResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<LoanResponse>> Create([FromBody] CreateLoanRequest request, CancellationToken ct)
    {
        var created = await _circulation.CreateLoanAsync(request, User.GetUserId(), ct);
        return CreatedAtAction(nameof(GetById), new { id = created.LoanId }, created);
    }

    [HttpPost("{id:long}/renew")]
    [Authorize(Roles = "LIBRARIAN,ADMINISTRATOR,READER")]
    [ProducesResponseType(typeof(RenewalResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<RenewalResponse>> Renew(
        long id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RenewLoanRequest? request,
        CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.RenewLoanAsync(id, User.GetUserId(), scopedReaderId, ct));
    }

    [HttpGet("{id:long}/renewals")]
    [ProducesResponseType(typeof(IReadOnlyList<RenewalHistoryItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RenewalHistoryItem>>> GetRenewals(long id, CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.GetRenewalHistoryAsync(id, scopedReaderId, ct));
    }

    [HttpGet("{id:long}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<LoanStatusHistoryItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LoanStatusHistoryItem>>> GetStatusHistory(long id, CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.GetLoanStatusHistoryAsync(id, scopedReaderId, ct));
    }

    [HttpPost("{id:long}/return")]
    [Authorize(Roles = "LIBRARIAN,ADMINISTRATOR")]
    [ProducesResponseType(typeof(ReturnResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReturnResponse>> Return(
        long id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReturnLoanRequest? request,
        CancellationToken ct)
    {
        return Ok(await _circulation.ReturnLoanAsync(id, request ?? new ReturnLoanRequest(), User.GetUserId(), ct));
    }

    private long? ResolveScopedReaderId()
    {
        if (!User.IsReaderOnly())
        {
            return null;
        }

        return User.GetReaderId()
            ?? throw ApiException.Forbidden("READER_PROFILE_MISSING", "Authenticated user has no linked reader profile.");
    }
}

