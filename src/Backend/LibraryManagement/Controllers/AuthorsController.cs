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
[Route("authors")]
[Authorize]
public class AuthorsController : ControllerBase
{
    private readonly LibraryDbContext _db;

    public AuthorsController(LibraryDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<AuthorResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AuthorResponse>>> GetAll(
        [FromQuery] PagedRequest paging,
        [FromQuery] string? q,
        CancellationToken ct)
    {
        var query = _db.Authors.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(a => a.FullName.Contains(term));
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderBy(a => a.FullName)
            .Skip(paging.SkipCount)
            .Take(paging.EffectivePageSize)
            .Select(a => new AuthorResponse
            {
                AuthorId = a.AuthorId,
                FullName = a.FullName,
                Biography = a.Biography,
                BirthYear = a.BirthYear
            })
            .ToListAsync(ct);

        return Ok(MappingHelpers.ToPagedResponse(items, paging.EffectivePage, paging.EffectivePageSize, total));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(AuthorResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthorResponse>> GetById(long id, CancellationToken ct)
    {
        var author = await _db.Authors.AsNoTracking().FirstOrDefaultAsync(a => a.AuthorId == id, ct)
            ?? throw ApiException.NotFound("AUTHOR_NOT_FOUND", $"Author {id} was not found.");

        return Ok(ToResponse(author));
    }

    [HttpPost]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(AuthorResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AuthorResponse>> Create([FromBody] CreateAuthorRequest request, CancellationToken ct)
    {
        var author = new Author
        {
            FullName = request.ResolveFullName(),
            Biography = request.Biography?.Trim(),
            BirthYear = request.BirthYear
        };

        _db.Authors.Add(author);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = author.AuthorId }, ToResponse(author));
    }

    [HttpPatch("{id:long}")]
    [HttpPut("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(AuthorResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthorResponse>> Update(long id, [FromBody] UpdateAuthorRequest request, CancellationToken ct)
    {
        var author = await _db.Authors.FirstOrDefaultAsync(a => a.AuthorId == id, ct)
            ?? throw ApiException.NotFound("AUTHOR_NOT_FOUND", $"Author {id} was not found.");

        var resolvedName = request.ResolveFullName();
        if (!string.IsNullOrWhiteSpace(resolvedName))
        {
            author.FullName = resolvedName;
        }

        if (request.Biography is not null)
        {
            author.Biography = request.Biography.Trim();
        }

        if (request.BirthYear.HasValue)
        {
            author.BirthYear = request.BirthYear.Value;
        }

        await _db.SaveChangesAsync(ct);
        return Ok(ToResponse(author));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var author = await _db.Authors.FirstOrDefaultAsync(a => a.AuthorId == id, ct)
            ?? throw ApiException.NotFound("AUTHOR_NOT_FOUND", $"Author {id} was not found.");

        if (await _db.BookAuthors.AnyAsync(ba => ba.AuthorId == id, ct))
        {
            throw ApiException.Conflict("AUTHOR_IN_USE", "Cannot delete author because books reference them.");
        }

        _db.Authors.Remove(author);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static AuthorResponse ToResponse(Author a) => new()
    {
        AuthorId = a.AuthorId,
        FullName = a.FullName,
        Biography = a.Biography,
        BirthYear = a.BirthYear
    };
}

