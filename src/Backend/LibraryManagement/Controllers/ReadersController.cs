using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("readers")]
[Authorize]
public class ReadersController : ControllerBase
{
    private readonly LibraryDbContext _db;
    private readonly IReaderService _readerService;

    public ReadersController(LibraryDbContext db, IReaderService readerService)
    {
        _db = db;
        _readerService = readerService;
    }

    [HttpGet]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN,LIBRARY_MANAGER")]
    [ProducesResponseType(typeof(PagedResponse<ReaderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ReaderResponse>>> GetAll(
        [FromQuery] PagedRequest paging,
        [FromQuery] string? q,
        [FromQuery] ReaderStatus? status,
        CancellationToken ct)
    {
        var query = _db.Readers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(r =>
                r.FullName.Contains(term) ||
                r.CardNumber.Contains(term) ||
                r.Email.Contains(term));
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var readerIds = await query
            .OrderBy(r => r.ReaderId)
            .Skip(paging.SkipCount)
            .Take(paging.EffectivePageSize)
            .Select(r => r.ReaderId)
            .ToListAsync(ct);

        var items = new List<ReaderResponse>(readerIds.Count);
        foreach (var id in readerIds)
        {
            items.Add(await _readerService.GetReaderResponseAsync(id, ct));
        }

        return Ok(MappingHelpers.ToPagedResponse(items, paging.EffectivePage, paging.EffectivePageSize, total));
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(ReaderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReaderResponse>> GetOwnProfile(CancellationToken ct)
    {
        var readerId = User.GetReaderId()
            ?? throw ApiException.NotFound("READER_PROFILE_MISSING", "No reader profile is linked to this account.");

        return Ok(await _readerService.GetReaderResponseAsync(readerId, ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ReaderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReaderResponse>> GetById(long id, CancellationToken ct)
    {
        if (User.IsReaderOnly() && User.GetReaderId() != id)
        {
            throw ApiException.Forbidden("FORBIDDEN", "Readers can only view their own profile.");
        }

        return Ok(await _readerService.GetReaderResponseAsync(id, ct));
    }

    [HttpPost]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(ReaderResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ReaderResponse>> Register([FromBody] RegisterReaderRequest request, CancellationToken ct)
    {
        var response = await _readerService.RegisterReaderAsync(request, User.GetUserId(), ct);
        return CreatedAtAction(nameof(GetById), new { id = response.ReaderId }, response);
    }

    [HttpPatch("{id:long}")]
    [HttpPut("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(ReaderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReaderResponse>> Update(long id, [FromBody] UpdateReaderRequest request, CancellationToken ct)
    {
        var reader = await _db.Readers.FirstOrDefaultAsync(r => r.ReaderId == id, ct)
            ?? throw ApiException.NotFound("READER_NOT_FOUND", $"Reader {id} was not found.");

        if (!string.IsNullOrWhiteSpace(request.FullName))
        {
            reader.FullName = request.FullName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var email = request.Email.Trim();
            if (email != reader.Email && await _db.Readers.AnyAsync(r => r.Email == email && r.ReaderId != id, ct))
            {
                throw ApiException.Conflict("DUPLICATE_EMAIL", $"Email '{email}' is already in use.");
            }
            reader.Email = email;
        }

        if (request.Phone is not null)
        {
            reader.Phone = request.Phone.Trim();
        }

        if (request.Address is not null)
        {
            reader.Address = request.Address.Trim();
        }

        await _db.SaveChangesAsync(ct);
        return Ok(await _readerService.GetReaderResponseAsync(id, ct));
    }

    [HttpPatch("{id:long}/status")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(ReaderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReaderResponse>> ChangeStatus(
        long id,
        [FromBody] ChangeReaderStatusRequest request,
        CancellationToken ct)
    {
        var reader = await _db.Readers.FirstOrDefaultAsync(r => r.ReaderId == id, ct)
            ?? throw ApiException.NotFound("READER_NOT_FOUND", $"Reader {id} was not found.");

        if (request.Status == ReaderStatus.CLOSED &&
            await _db.Loans.AnyAsync(l => l.ReaderId == id && l.Status == LoanStatus.ACTIVE, ct))
        {
            throw ApiException.Conflict("ACTIVE_LOANS_EXIST", "Cannot close reader account while active loans exist.");
        }

        reader.Status = request.Status;
        await _db.SaveChangesAsync(ct);

        return Ok(await _readerService.GetReaderResponseAsync(id, ct));
    }

    [HttpPost("{id:long}/memberships")]
    [HttpPost("{id:long}/renew-membership")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(ReaderResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ReaderResponse>> RenewMembership(
        long id,
        [FromBody] RenewMembershipRequest request,
        CancellationToken ct)
    {
        var updated = await _readerService.RenewMembershipAsync(id, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = updated.ReaderId }, updated);
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var reader = await _db.Readers
            .Include(r => r.Memberships)
            .FirstOrDefaultAsync(r => r.ReaderId == id, ct)
            ?? throw ApiException.NotFound("READER_NOT_FOUND", $"Reader {id} was not found.");

        if (await _db.Loans.AnyAsync(l => l.ReaderId == id, ct) ||
            await _db.Reservations.AnyAsync(r => r.ReaderId == id, ct) ||
            await _db.Penalties.AnyAsync(p => p.ReaderId == id, ct))
        {
            throw ApiException.Conflict("READER_IN_USE", "Cannot delete reader with historical loans, reservations, or penalties; change status to CLOSED instead.");
        }

        _db.Memberships.RemoveRange(reader.Memberships);
        _db.Readers.Remove(reader);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

