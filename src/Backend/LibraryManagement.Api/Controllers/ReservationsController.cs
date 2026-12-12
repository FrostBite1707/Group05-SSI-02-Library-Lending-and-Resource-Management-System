using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("api/reservations")]
[Authorize]
public class ReservationsController : ControllerBase
{
    private readonly ICirculationService _circulation;

    public ReservationsController(ICirculationService circulation)
    {
        _circulation = circulation;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ReservationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ReservationResponse>>> Search(
        [FromQuery] ReservationSearchRequest request,
        CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.SearchReservationsAsync(request, scopedReaderId, ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ReservationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReservationResponse>> GetById(long id, CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.GetReservationAsync(id, scopedReaderId, ct));
    }

    [HttpPost]
    [Authorize(Roles = "LIBRARIAN,ADMINISTRATOR,READER")]
    [ProducesResponseType(typeof(ReservationResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ReservationResponse>> Create(
        [FromBody] CreateReservationRequest request,
        CancellationToken ct)
    {
        var created = await _circulation.CreateReservationAsync(
            request,
            User.GetReaderId(),
            User.IsReaderOnly(),
            ct);

        return CreatedAtAction(nameof(GetById), new { id = created.ReservationId }, created);
    }

    [HttpPost("{id:long}/cancel")]
    [Authorize(Roles = "LIBRARIAN,ADMINISTRATOR,READER")]
    [ProducesResponseType(typeof(ReservationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReservationResponse>> Cancel(
        long id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelReservationRequest? request,
        CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.CancelReservationAsync(id, request, scopedReaderId, ct));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "LIBRARIAN,ADMINISTRATOR,READER")]
    [ProducesResponseType(typeof(ReservationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReservationResponse>> Delete(long id, CancellationToken ct)
    {
        var scopedReaderId = ResolveScopedReaderId();
        return Ok(await _circulation.CancelReservationAsync(id, null, scopedReaderId, ct));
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

