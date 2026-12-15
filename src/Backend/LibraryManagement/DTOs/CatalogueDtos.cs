using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.DTOs;

public class CreatePublisherRequest
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(80)]
    public string? Country { get; set; }

    [Url]
    [MaxLength(200)]
    public string? Website { get; set; }
}

public class UpdatePublisherRequest
{
    [MaxLength(150)]
    public string? Name { get; set; }

    [MaxLength(80)]
    public string? Country { get; set; }

    [Url]
    [MaxLength(200)]
    public string? Website { get; set; }
}

public class PublisherResponse
{
    public long PublisherId { get; set; }
    public long Id => PublisherId;
    public string Name { get; set; } = string.Empty;
    public string? Country { get; set; }
    public string? Website { get; set; }
}

public class CreateAuthorRequest : IValidatableObject
{
    [MaxLength(150)]
    public string? FullName { get; set; }

    [MaxLength(150)]
    public string? Name { get; set; }

    public string? Biography { get; set; }

    [Range(1000, 2100)]
    public short? BirthYear { get; set; }

    public string ResolveFullName() => (string.IsNullOrWhiteSpace(FullName) ? Name : FullName)?.Trim() ?? string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(ResolveFullName()))
        {
            yield return new ValidationResult(
                "Author name (fullName or name) is required.",
                [nameof(FullName), nameof(Name)]);
        }
    }
}

public class UpdateAuthorRequest
{
    [MaxLength(150)]
    public string? FullName { get; set; }

    [MaxLength(150)]
    public string? Name { get; set; }

    public string? Biography { get; set; }

    [Range(1000, 2100)]
    public short? BirthYear { get; set; }

    public string? ResolveFullName()
    {
        var value = !string.IsNullOrWhiteSpace(FullName) ? FullName : Name;
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

public class AuthorResponse
{
    public long AuthorId { get; set; }
    public long Id => AuthorId;
    public string FullName { get; set; } = string.Empty;
    public string Name => FullName;
    public string? Biography { get; set; }
    public short? BirthYear { get; set; }
}

public class CreateCategoryRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public long? ParentCategoryId { get; set; }

    [MaxLength(255)]
    public string? Description { get; set; }
}

public class UpdateCategoryRequest
{
    [MaxLength(100)]
    public string? Name { get; set; }

    public long? ParentCategoryId { get; set; }

    [MaxLength(255)]
    public string? Description { get; set; }
}

public class CategoryResponse
{
    public long CategoryId { get; set; }
    public long Id => CategoryId;
    public string Name { get; set; } = string.Empty;
    public long? ParentCategoryId { get; set; }
    public string? ParentName { get; set; }
    public string? Description { get; set; }
}

public class CreateBookRequest
{
    [Required]
    [Isbn13]
    public string Isbn { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Subtitle { get; set; }

    [Required]
    [Range(1, long.MaxValue)]
    public long PublisherId { get; set; }

    [Required]
    [Range(1, long.MaxValue)]
    public long CategoryId { get; set; }

    [Required]
    [MinLength(1)]
    public IReadOnlyList<long> AuthorIds { get; set; } = Array.Empty<long>();

    [Required]
    [PublicationYearRange]
    public int PublicationYear { get; set; }

    [MaxLength(30)]
    public string? Edition { get; set; }

    [RegularExpression(@"^[a-zA-Z]{2}$", ErrorMessage = "Language must be a 2-letter ISO code.")]
    public string Language { get; set; } = "en";

    [Range(1, int.MaxValue)]
    public int? PageCount { get; set; }

    public string? Description { get; set; }
}

public class UpdateBookRequest : IValidatableObject
{
    [MaxLength(255)]
    public string? Title { get; set; }

    [MaxLength(255)]
    public string? Subtitle { get; set; }

    [Range(1, long.MaxValue)]
    public long? PublisherId { get; set; }

    [Range(1, long.MaxValue)]
    public long? CategoryId { get; set; }

    public IReadOnlyList<long>? AuthorIds { get; set; }

    [PublicationYearRange]
    public int? PublicationYear { get; set; }

    [MaxLength(30)]
    public string? Edition { get; set; }

    [RegularExpression(@"^[a-zA-Z]{2}$", ErrorMessage = "Language must be a 2-letter ISO code.")]
    public string? Language { get; set; }

    [Range(1, int.MaxValue)]
    public int? PageCount { get; set; }

    public string? Description { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AuthorIds is { Count: 0 })
        {
            yield return new ValidationResult(
                "At least one author is required when updating authors.",
                [nameof(AuthorIds)]);
        }
    }
}

public class BookSearchRequest : PagedRequest
{
    public string? Q { get; set; }

    [MaxLength(20)]
    public string? Isbn { get; set; }

    public long? CategoryId { get; set; }
    public long? AuthorId { get; set; }
    public long? PublisherId { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public bool? AvailableOnly { get; set; }

    [RegularExpression(@"^(title|year|publicationYear|popularity)$", ErrorMessage = "Sort must be one of: title, year, publicationYear, popularity.")]
    public string? Sort { get; set; }

    [RegularExpression(@"^(title|year|publicationYear|popularity)$", ErrorMessage = "SortBy must be one of: title, year, publicationYear, popularity.")]
    public string? SortBy { get; set; }

    [RegularExpression(@"^(asc|desc)$", ErrorMessage = "SortDir must be asc or desc.")]
    public string? SortDir { get; set; }
}

public class BookResponse
{
    public long BookId { get; set; }
    public long Id => BookId;
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public PublisherResponse Publisher { get; set; } = null!;
    public long PublisherId => Publisher?.PublisherId ?? 0;
    public string PublisherName => Publisher?.Name ?? string.Empty;
    public CategoryResponse Category { get; set; } = null!;
    public long CategoryId => Category?.CategoryId ?? 0;
    public string CategoryName => Category?.Name ?? string.Empty;
    public IReadOnlyList<AuthorResponse> Authors { get; set; } = Array.Empty<AuthorResponse>();
    public IReadOnlyList<string> AuthorNames => Authors.Select(a => a.FullName).ToArray();
    public IReadOnlyList<AuthorResponse> AuthorDetails => Authors;
    public IReadOnlyList<CopySummary> Copies { get; set; } = Array.Empty<CopySummary>();
    public int PublicationYear { get; set; }
    public string? Edition { get; set; }
    public string Language { get; set; } = "en";
    public int? PageCount { get; set; }
    public string? Description { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int PendingReservations { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BookListItemResponse
{
    public long BookId { get; set; }
    public long Id => BookId;
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public IReadOnlyList<string> Authors { get; set; } = Array.Empty<string>();
    public long CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public long PublisherId { get; set; }
    public string PublisherName { get; set; } = string.Empty;
    public int PublicationYear { get; set; }
    public int AvailableCopies { get; set; }
    public int TotalCopies { get; set; }
}

