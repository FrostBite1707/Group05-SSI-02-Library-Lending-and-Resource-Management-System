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
[Route("publishers")]
[Authorize]
public class PublishersController : ControllerBase
{
    private readonly LibraryDbContext _db;

    public PublishersController(LibraryDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<PublisherResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<PublisherResponse>>> GetAll(
        [FromQuery] PagedRequest paging,
        [FromQuery] string? q,
        CancellationToken ct)
    {
        var query = _db.Publishers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p => p.Name.Contains(term));
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderBy(p => p.Name)
            .Skip(paging.SkipCount)
            .Take(paging.EffectivePageSize)
            .Select(p => new PublisherResponse
            {
                PublisherId = p.PublisherId,
                Name = p.Name,
                Country = p.Country,
                Website = p.Website
            })
            .ToListAsync(ct);

        return Ok(MappingHelpers.ToPagedResponse(items, paging.EffectivePage, paging.EffectivePageSize, total));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(PublisherResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PublisherResponse>> GetById(long id, CancellationToken ct)
    {
        var publisher = await _db.Publishers.AsNoTracking().FirstOrDefaultAsync(p => p.PublisherId == id, ct)
            ?? throw ApiException.NotFound("PUBLISHER_NOT_FOUND", $"Publisher {id} was not found.");

        return Ok(ToResponse(publisher));
    }

    [HttpPost]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(PublisherResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<PublisherResponse>> Create([FromBody] CreatePublisherRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await _db.Publishers.AnyAsync(p => p.Name == name, ct))
        {
            throw ApiException.Conflict("DUPLICATE_PUBLISHER", $"Publisher '{name}' already exists.");
        }

        var publisher = new Publisher
        {
            Name = name,
            Country = request.Country?.Trim(),
            Website = request.Website?.Trim()
        };

        _db.Publishers.Add(publisher);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = publisher.PublisherId }, ToResponse(publisher));
    }

    [HttpPatch("{id:long}")]
    [HttpPut("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(PublisherResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PublisherResponse>> Update(long id, [FromBody] UpdatePublisherRequest request, CancellationToken ct)
    {
        var publisher = await _db.Publishers.FirstOrDefaultAsync(p => p.PublisherId == id, ct)
            ?? throw ApiException.NotFound("PUBLISHER_NOT_FOUND", $"Publisher {id} was not found.");

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var name = request.Name.Trim();
            if (name != publisher.Name && await _db.Publishers.AnyAsync(p => p.Name == name && p.PublisherId != id, ct))
            {
                throw ApiException.Conflict("DUPLICATE_PUBLISHER", $"Publisher '{name}' already exists.");
            }
            publisher.Name = name;
        }

        if (request.Country is not null)
        {
            publisher.Country = request.Country.Trim();
        }

        if (request.Website is not null)
        {
            publisher.Website = request.Website.Trim();
        }

        await _db.SaveChangesAsync(ct);
        return Ok(ToResponse(publisher));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var publisher = await _db.Publishers.FirstOrDefaultAsync(p => p.PublisherId == id, ct)
            ?? throw ApiException.NotFound("PUBLISHER_NOT_FOUND", $"Publisher {id} was not found.");

        if (await _db.Books.AnyAsync(b => b.PublisherId == id, ct))
        {
            throw ApiException.Conflict("PUBLISHER_IN_USE", "Cannot delete publisher because books reference it.");
        }

        _db.Publishers.Remove(publisher);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static PublisherResponse ToResponse(Publisher p) => new()
    {
        PublisherId = p.PublisherId,
        Name = p.Name,
        Country = p.Country,
        Website = p.Website
    };
}

