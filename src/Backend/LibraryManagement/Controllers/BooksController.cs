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
[Route("books")]
[Authorize]
public class BooksController : ControllerBase
{
    private readonly LibraryDbContext _db;

    public BooksController(LibraryDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<BookListItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<BookListItemResponse>>> Search(
        [FromQuery] BookSearchRequest request,
        CancellationToken ct)
    {
        var query = _db.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Publisher)
            .Include(b => b.BookAuthors)
                .ThenInclude(ba => ba.Author)
            .Include(b => b.Copies)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim();
            query = query.Where(b =>
                b.Title.Contains(term) ||
                (b.Subtitle != null && b.Subtitle.Contains(term)) ||
                (b.Description != null && b.Description.Contains(term)) ||
                b.BookAuthors.Any(ba => ba.Author.FullName.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(request.Isbn))
        {
            var normalizedIsbn = Isbn13Attribute.NormalizeIsbn(request.Isbn);
            query = query.Where(b => b.Isbn == normalizedIsbn);
        }

        if (request.CategoryId.HasValue)
        {
            var categoryIds = await GetCategorySubtreeIdsAsync(request.CategoryId.Value, ct);
            query = query.Where(b => categoryIds.Contains(b.CategoryId));
        }

        if (request.AuthorId.HasValue)
        {
            query = query.Where(b => b.BookAuthors.Any(ba => ba.AuthorId == request.AuthorId.Value));
        }

        if (request.PublisherId.HasValue)
        {
            query = query.Where(b => b.PublisherId == request.PublisherId.Value);
        }

        if (request.YearFrom.HasValue)
        {
            query = query.Where(b => b.PublicationYear >= request.YearFrom.Value);
        }

        if (request.YearTo.HasValue)
        {
            query = query.Where(b => b.PublicationYear <= request.YearTo.Value);
        }

        if (request.AvailableOnly == true)
        {
            query = query.Where(b => b.Copies.Any(c => c.Status == CopyStatus.AVAILABLE));
        }

        var effectiveSort = (request.SortBy ?? request.Sort)?.ToLowerInvariant();
        var descending = string.Equals(request.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

        query = effectiveSort switch
        {
            "year" or "publicationyear" => descending || string.IsNullOrWhiteSpace(request.SortDir)
                ? query.OrderByDescending(b => b.PublicationYear).ThenBy(b => b.Title)
                : query.OrderBy(b => b.PublicationYear).ThenBy(b => b.Title),
            "popularity" => descending || string.IsNullOrWhiteSpace(request.SortDir)
                ? query.OrderByDescending(b => b.Copies.SelectMany(c => c.Loans).Count()).ThenBy(b => b.Title)
                : query.OrderBy(b => b.Copies.SelectMany(c => c.Loans).Count()).ThenBy(b => b.Title),
            _ => descending
                ? query.OrderByDescending(b => b.Title)
                : query.OrderBy(b => b.Title)
        };

        var total = await query.LongCountAsync(ct);
        var books = await query
            .Skip(request.SkipCount)
            .Take(request.EffectivePageSize)
            .ToListAsync(ct);

        var items = books.Select(b => new BookListItemResponse
        {
            BookId = b.BookId,
            Isbn = b.Isbn,
            Title = b.Title,
            Authors = b.BookAuthors.OrderBy(ba => ba.AuthorOrder).Select(ba => ba.Author.FullName).ToArray(),
            CategoryId = b.CategoryId,
            CategoryName = b.Category.Name,
            PublisherId = b.PublisherId,
            PublisherName = b.Publisher.Name,
            PublicationYear = b.PublicationYear,
            AvailableCopies = b.Copies.Count(c => c.Status == CopyStatus.AVAILABLE),
            TotalCopies = b.Copies.Count
        }).ToArray();

        return Ok(MappingHelpers.ToPagedResponse(items, request.EffectivePage, request.EffectivePageSize, total));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(BookResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookResponse>> GetById(long id, CancellationToken ct)
    {
        return Ok(await BuildBookResponseAsync(id, ct));
    }

    [HttpGet("{id:long}/availability")]
    [ProducesResponseType(typeof(CopyAvailabilityResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CopyAvailabilityResponse>> GetAvailability(long id, CancellationToken ct)
    {
        if (!await _db.Books.AnyAsync(b => b.BookId == id, ct))
        {
            throw ApiException.NotFound("BOOK_NOT_FOUND", $"Book {id} was not found.");
        }

        var copies = await _db.Copies
            .AsNoTracking()
            .Where(c => c.BookId == id)
            .Select(c => c.Status)
            .ToListAsync(ct);

        var nextDueDate = await _db.Loans
            .AsNoTracking()
            .Where(l => l.Copy.BookId == id && l.Status == LoanStatus.ACTIVE)
            .OrderBy(l => l.DueDate)
            .Select(l => (DateOnly?)l.DueDate)
            .FirstOrDefaultAsync(ct);

        var queueLength = await _db.Reservations
            .CountAsync(r => r.BookId == id && r.Status == ReservationStatus.PENDING, ct);

        return Ok(new CopyAvailabilityResponse
        {
            BookId = id,
            TotalCopies = copies.Count,
            Available = copies.Count(s => s == CopyStatus.AVAILABLE),
            OnLoan = copies.Count(s => s == CopyStatus.ON_LOAN),
            OnHold = copies.Count(s => s == CopyStatus.ON_HOLD),
            Damaged = copies.Count(s => s == CopyStatus.DAMAGED),
            Lost = copies.Count(s => s == CopyStatus.LOST),
            Withdrawn = copies.Count(s => s == CopyStatus.WITHDRAWN),
            NextDueDate = nextDueDate,
            QueueLength = queueLength
        });
    }

    [HttpPost]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(BookResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BookResponse>> Create([FromBody] CreateBookRequest request, CancellationToken ct)
    {
        var normalizedIsbn = Isbn13Attribute.NormalizeIsbn(request.Isbn);
        if (await _db.Books.AnyAsync(b => b.Isbn == normalizedIsbn, ct))
        {
            throw ApiException.Conflict("DUPLICATE_ISBN", $"A book with ISBN '{normalizedIsbn}' already exists.");
        }

        await ValidateReferencesAsync(request.PublisherId, request.CategoryId, request.AuthorIds, ct);

        var distinctAuthorIds = request.AuthorIds.Distinct().ToList();
        var book = new Book
        {
            Isbn = normalizedIsbn,
            Title = request.Title.Trim(),
            Subtitle = request.Subtitle?.Trim(),
            PublisherId = request.PublisherId,
            CategoryId = request.CategoryId,
            PublicationYear = (short)request.PublicationYear,
            Edition = request.Edition?.Trim(),
            Language = request.Language.ToLowerInvariant(),
            PageCount = request.PageCount,
            Description = request.Description?.Trim(),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = User.GetUserId()
        };

        for (var i = 0; i < distinctAuthorIds.Count; i++)
        {
            book.BookAuthors.Add(new BookAuthor
            {
                AuthorId = distinctAuthorIds[i],
                AuthorOrder = (short)(i + 1)
            });
        }

        _db.Books.Add(book);
        await _db.SaveChangesAsync(ct);

        var response = await BuildBookResponseAsync(book.BookId, ct);
        return CreatedAtAction(nameof(GetById), new { id = book.BookId }, response);
    }

    [HttpPatch("{id:long}")]
    [HttpPut("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(BookResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookResponse>> Update(long id, [FromBody] UpdateBookRequest request, CancellationToken ct)
    {
        var book = await _db.Books
            .Include(b => b.BookAuthors)
            .FirstOrDefaultAsync(b => b.BookId == id, ct)
            ?? throw ApiException.NotFound("BOOK_NOT_FOUND", $"Book {id} was not found.");

        await ValidateReferencesAsync(request.PublisherId, request.CategoryId, request.AuthorIds, ct);

        if (!string.IsNullOrWhiteSpace(request.Title))
        {
            book.Title = request.Title.Trim();
        }

        if (request.Subtitle is not null)
        {
            book.Subtitle = request.Subtitle.Trim();
        }

        if (request.PublisherId.HasValue)
        {
            book.PublisherId = request.PublisherId.Value;
        }

        if (request.CategoryId.HasValue)
        {
            book.CategoryId = request.CategoryId.Value;
        }

        if (request.PublicationYear.HasValue)
        {
            book.PublicationYear = (short)request.PublicationYear.Value;
        }

        if (request.Edition is not null)
        {
            book.Edition = request.Edition.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Language))
        {
            book.Language = request.Language.ToLowerInvariant();
        }

        if (request.PageCount.HasValue)
        {
            book.PageCount = request.PageCount.Value;
        }

        if (request.Description is not null)
        {
            book.Description = request.Description.Trim();
        }

        if (request.AuthorIds is not null)
        {
            var distinctAuthorIds = request.AuthorIds.Distinct().ToList();
            book.BookAuthors.Clear();
            for (var i = 0; i < distinctAuthorIds.Count; i++)
            {
                book.BookAuthors.Add(new BookAuthor
                {
                    BookId = book.BookId,
                    AuthorId = distinctAuthorIds[i],
                    AuthorOrder = (short)(i + 1)
                });
            }
        }

        await _db.SaveChangesAsync(ct);
        return Ok(await BuildBookResponseAsync(id, ct));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.BookId == id, ct)
            ?? throw ApiException.NotFound("BOOK_NOT_FOUND", $"Book {id} was not found.");

        if (await _db.Copies.AnyAsync(c => c.BookId == id, ct) ||
            await _db.Reservations.AnyAsync(r => r.BookId == id, ct))
        {
            throw ApiException.Conflict("BOOK_IN_USE", "Cannot delete book because copies or reservations reference it.");
        }

        _db.Books.Remove(book);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("{bookId:long}/copies")]
    [ProducesResponseType(typeof(IReadOnlyList<CopyResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CopyResponse>>> GetBookCopies(long bookId, CancellationToken ct)
    {
        if (!await _db.Books.AnyAsync(b => b.BookId == bookId, ct))
        {
            throw ApiException.NotFound("BOOK_NOT_FOUND", $"Book {bookId} was not found.");
        }

        var copies = await _db.Copies
            .AsNoTracking()
            .Include(c => c.Book)
                .ThenInclude(b => b.BookAuthors)
                    .ThenInclude(ba => ba.Author)
            .Include(c => c.Loans.Where(l => l.Status == LoanStatus.ACTIVE))
                .ThenInclude(l => l.Reader)
            .Where(c => c.BookId == bookId)
            .OrderBy(c => c.CopyCode)
            .ToListAsync(ct);

        var items = copies.Select(CopiesController.MapCopyResponse).ToArray();
        return Ok(items);
    }

    [HttpPost("{bookId:long}/copies")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(CopyResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CopyResponse>> AddCopy(
        long bookId,
        [FromBody] CreateCopyRequest request,
        CancellationToken ct)
    {
        var book = await _db.Books
            .Include(b => b.BookAuthors)
                .ThenInclude(ba => ba.Author)
            .FirstOrDefaultAsync(b => b.BookId == bookId, ct)
            ?? throw ApiException.NotFound("BOOK_NOT_FOUND", $"Book {bookId} was not found.");

        var copyCode = request.CopyCode.Trim().ToUpperInvariant();
        if (await _db.Copies.AnyAsync(c => c.CopyCode == copyCode, ct))
        {
            throw ApiException.Conflict("DUPLICATE_COPY_CODE", $"Copy code '{copyCode}' already exists.");
        }

        var copy = new Copy
        {
            BookId = bookId,
            CopyCode = copyCode,
            Status = request.Status,
            ConditionNote = request.ConditionNote?.Trim(),
            ShelfLocation = request.ShelfLocation?.Trim(),
            AcquiredDate = request.AcquiredDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            Price = request.Price,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Copies.Add(copy);
        await _db.SaveChangesAsync(ct);

        copy.Book = book;
        return CreatedAtAction(
            nameof(CopiesController.GetById),
            "Copies",
            new { id = copy.CopyId },
            CopiesController.MapCopyResponse(copy));
    }

    private async Task ValidateReferencesAsync(
        long? publisherId,
        long? categoryId,
        IReadOnlyList<long>? authorIds,
        CancellationToken ct)
    {
        if (publisherId.HasValue && !await _db.Publishers.AnyAsync(p => p.PublisherId == publisherId.Value, ct))
        {
            throw ApiException.NotFound("PUBLISHER_NOT_FOUND", $"Publisher {publisherId.Value} was not found.");
        }

        if (categoryId.HasValue && !await _db.Categories.AnyAsync(c => c.CategoryId == categoryId.Value, ct))
        {
            throw ApiException.NotFound("CATEGORY_NOT_FOUND", $"Category {categoryId.Value} was not found.");
        }

        if (authorIds is not null)
        {
            var distinctIds = authorIds.Distinct().ToList();
            var foundCount = await _db.Authors.CountAsync(a => distinctIds.Contains(a.AuthorId), ct);
            if (foundCount != distinctIds.Count)
            {
                throw ApiException.NotFound("AUTHOR_NOT_FOUND", "One or more specified authors were not found.");
            }
        }
    }

    private async Task<HashSet<long>> GetCategorySubtreeIdsAsync(long rootCategoryId, CancellationToken ct)
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .Select(c => new { c.CategoryId, c.ParentCategoryId })
            .ToListAsync(ct);

        var result = new HashSet<long> { rootCategoryId };
        var queue = new Queue<long>();
        queue.Enqueue(rootCategoryId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var child in categories.Where(c => c.ParentCategoryId == current))
            {
                if (result.Add(child.CategoryId))
                {
                    queue.Enqueue(child.CategoryId);
                }
            }
        }

        return result;
    }

    private async Task<BookResponse> BuildBookResponseAsync(long bookId, CancellationToken ct)
    {
        var book = await _db.Books
            .AsNoTracking()
            .Include(b => b.Publisher)
            .Include(b => b.Category)
                .ThenInclude(c => c.ParentCategory)
            .Include(b => b.BookAuthors)
                .ThenInclude(ba => ba.Author)
            .Include(b => b.Copies)
            .FirstOrDefaultAsync(b => b.BookId == bookId, ct)
            ?? throw ApiException.NotFound("BOOK_NOT_FOUND", $"Book {bookId} was not found.");

        var pendingReservations = await _db.Reservations
            .CountAsync(r => r.BookId == bookId && r.Status == ReservationStatus.PENDING, ct);

        return new BookResponse
        {
            BookId = book.BookId,
            Isbn = book.Isbn,
            Title = book.Title,
            Subtitle = book.Subtitle,
            Publisher = new PublisherResponse
            {
                PublisherId = book.Publisher.PublisherId,
                Name = book.Publisher.Name,
                Country = book.Publisher.Country,
                Website = book.Publisher.Website
            },
            Category = new CategoryResponse
            {
                CategoryId = book.Category.CategoryId,
                Name = book.Category.Name,
                ParentCategoryId = book.Category.ParentCategoryId,
                ParentName = book.Category.ParentCategory?.Name,
                Description = book.Category.Description
            },
            Authors = book.BookAuthors
                .OrderBy(ba => ba.AuthorOrder)
                .Select(ba => new AuthorResponse
                {
                    AuthorId = ba.Author.AuthorId,
                    FullName = ba.Author.FullName,
                    Biography = ba.Author.Biography,
                    BirthYear = ba.Author.BirthYear
                })
                .ToArray(),
            Copies = book.Copies
                .OrderBy(c => c.CopyCode)
                .Select(MappingHelpers.ToCopySummary)
                .ToArray(),
            PublicationYear = book.PublicationYear,
            Edition = book.Edition,
            Language = book.Language,
            PageCount = book.PageCount,
            Description = book.Description,
            TotalCopies = book.Copies.Count,
            AvailableCopies = book.Copies.Count(c => c.Status == CopyStatus.AVAILABLE),
            PendingReservations = pendingReservations,
            CreatedAt = book.CreatedAt
        };
    }
}

