using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("api/penalties")]
[Authorize]
public class PenaltiesController : ControllerBase
{
    private readonly ICirculationService _circulation;

    public PenaltiesController(ICirculationService circulation)
    {
        _circulation = circulation;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<PenaltyResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<PenaltyResponse>>> Search(
        [FromQuery] PenaltySearchRequest request,
        CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.SearchPenaltiesAsync(request, scopedReaderId, ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(PenaltyResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PenaltyResponse>> GetById(long id, CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.GetPenaltyAsync(id, scopedReaderId, ct));
    }

    [HttpPost("calculate")]
    [Authorize(Roles = "LIBRARIAN,ADMINISTRATOR")]
    [ProducesResponseType(typeof(CalculatePenaltiesResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CalculatePenaltiesResponse>> Calculate(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CalculatePenaltiesRequest? request,
        CancellationToken ct)
    {
        return Ok(await _circulation.CalculatePenaltiesAsync(request ?? new CalculatePenaltiesRequest(), ct));
    }

    [HttpPost("{id:long}/waive")]
    [Authorize(Roles = "LIBRARY_MANAGER,ADMINISTRATOR")]
    [ProducesResponseType(typeof(PenaltyResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PenaltyResponse>> Waive(
        long id,
        [FromBody] WaivePenaltyRequest request,
        CancellationToken ct)
    {
        return Ok(await _circulation.WaivePenaltyAsync(id, request, User.GetUserId(), ct));
    }

    [HttpGet("{penaltyId:long}/payments")]
    [ProducesResponseType(typeof(IReadOnlyList<PaymentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PaymentResponse>>> GetPayments(long penaltyId, CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.GetPaymentsByPenaltyAsync(penaltyId, scopedReaderId, ct));
    }

    [HttpPost("{penaltyId:long}/payments")]
    [HttpPost("{penaltyId:long}/pay")]
    [Authorize(Roles = "LIBRARIAN,ADMINISTRATOR")]
    [ProducesResponseType(typeof(CreatePaymentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CreatePaymentResponse>> CreatePayment(
        long penaltyId,
        [FromBody] CreatePaymentRequest request,
        CancellationToken ct)
    {
        var created = await _circulation.CreatePaymentAsync(penaltyId, request, User.GetUserId(), ct);
        return CreatedAtAction(nameof(GetPayments), new { penaltyId }, created);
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

