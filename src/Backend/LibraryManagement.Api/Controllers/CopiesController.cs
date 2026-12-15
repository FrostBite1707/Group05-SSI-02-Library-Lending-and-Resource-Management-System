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
[Route("api/copies")]
[Authorize]
public class CopiesController : ControllerBase
{
    private readonly LibraryDbContext _db;

    public CopiesController(LibraryDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<CopyResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<CopyResponse>>> GetAll(
        [FromQuery] PagedRequest paging,
        [FromQuery] long? bookId,
        [FromQuery] CopyStatus? status,
        CancellationToken ct)
    {
        var query = _db.Copies
            .AsNoTracking()
            .Include(c => c.Book)
                .ThenInclude(b => b.BookAuthors)
                    .ThenInclude(ba => ba.Author)
            .Include(c => c.Loans.Where(l => l.Status == LoanStatus.ACTIVE))
                .ThenInclude(l => l.Reader)
            .AsQueryable();

        if (bookId.HasValue)
        {
            query = query.Where(c => c.BookId == bookId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var copies = await query
            .OrderBy(c => c.CopyCode)
            .Skip(paging.Page * paging.Size)
            .Take(paging.Size)
            .ToListAsync(ct);

        var items = copies.Select(MapCopyResponse).ToArray();
        return Ok(MappingHelpers.ToPagedResponse(items, paging.Page, paging.Size, total));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(CopyResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CopyResponse>> GetById(long id, CancellationToken ct)
    {
        var copy = await LoadCopyAsync(id, asNoTracking: true, ct)
            ?? throw ApiException.NotFound("COPY_NOT_FOUND", $"Copy {id} was not found.");

        return Ok(MapCopyResponse(copy));
    }

    [HttpPatch("{id:long}")]
    [HttpPut("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(CopyResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CopyResponse>> Update(long id, [FromBody] UpdateCopyRequest request, CancellationToken ct)
    {
        var copy = await LoadCopyAsync(id, asNoTracking: false, ct)
            ?? throw ApiException.NotFound("COPY_NOT_FOUND", $"Copy {id} was not found.");

        if (request.ConditionNote is not null)
        {
            copy.ConditionNote = request.ConditionNote.Trim();
        }

        if (request.ShelfLocation is not null)
        {
            copy.ShelfLocation = request.ShelfLocation.Trim();
        }

        if (request.Price.HasValue)
        {
            copy.Price = request.Price.Value;
        }

        copy.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(MapCopyResponse(copy));
    }

    [HttpPatch("{id:long}/status")]
    [HttpPut("{id:long}/status")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(CopyResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CopyResponse>> ChangeStatus(
        long id,
        [FromBody] ChangeCopyStatusRequest request,
        CancellationToken ct)
    {
        var copy = await LoadCopyAsync(id, asNoTracking: false, ct)
            ?? throw ApiException.NotFound("COPY_NOT_FOUND", $"Copy {id} was not found.");

        if (copy.Status == CopyStatus.ON_LOAN ||
            await _db.Loans.AnyAsync(l => l.CopyId == id && l.Status == LoanStatus.ACTIVE, ct))
        {
            throw ApiException.Conflict("COPY_ON_LOAN", "Cannot manually change status while copy is ON_LOAN; process a return instead.");
        }

        if (copy.Status == CopyStatus.ON_HOLD ||
            await _db.Reservations.AnyAsync(r => r.AssignedCopyId == id && r.Status == ReservationStatus.READY, ct))
        {
            throw ApiException.Conflict("COPY_ON_HOLD", "Cannot manually change status while copy is ON_HOLD for a reservation.");
        }

        copy.Status = request.Status;
        if (!string.IsNullOrWhiteSpace(request.Reason))
        {
            copy.ConditionNote = request.Reason.Trim();
        }
        copy.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(MapCopyResponse(copy));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var copy = await _db.Copies.FirstOrDefaultAsync(c => c.CopyId == id, ct)
            ?? throw ApiException.NotFound("COPY_NOT_FOUND", $"Copy {id} was not found.");

        if (await _db.Loans.AnyAsync(l => l.CopyId == id, ct) ||
            await _db.Reservations.AnyAsync(r => r.AssignedCopyId == id, ct))
        {
            throw ApiException.Conflict("COPY_IN_USE", "Cannot delete copy because loans or reservations reference it; mark it WITHDRAWN instead.");
        }

        _db.Copies.Remove(copy);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    internal static CopyResponse MapCopyResponse(Copy copy)
    {
        var activeLoan = copy.Loans.FirstOrDefault(l => l.Status == LoanStatus.ACTIVE);
        return new CopyResponse
        {
            CopyId = copy.CopyId,
            CopyCode = copy.CopyCode,
            Status = copy.Status,
            Book = MappingHelpers.ToBookSummary(copy.Book),
            ConditionNote = copy.ConditionNote,
            ShelfLocation = copy.ShelfLocation,
            AcquiredDate = copy.AcquiredDate,
            Price = copy.Price,
            UpdatedAt = copy.UpdatedAt,
            CurrentLoan = activeLoan is null ? null : new CurrentLoanSummary
            {
                LoanId = activeLoan.LoanId,
                ReaderName = activeLoan.Reader.FullName,
                DueDate = activeLoan.DueDate
            }
        };
    }

    private async Task<Copy?> LoadCopyAsync(long id, bool asNoTracking, CancellationToken ct)
    {
        IQueryable<Copy> query = _db.Copies
            .Include(c => c.Book)
                .ThenInclude(b => b.BookAuthors)
                    .ThenInclude(ba => ba.Author)
            .Include(c => c.Loans.Where(l => l.Status == LoanStatus.ACTIVE))
                .ThenInclude(l => l.Reader);

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(c => c.CopyId == id, ct);
    }
}

