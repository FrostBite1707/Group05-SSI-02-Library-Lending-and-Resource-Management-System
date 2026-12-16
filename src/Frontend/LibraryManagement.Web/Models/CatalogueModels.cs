using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Web.Models;

public class BookSummaryDto
{
    public long Id { get; set; }
    public long BookId { get => Id; set { if (value > 0) Id = value; } }
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int PublicationYear { get; set; }
    public long CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public long PublisherId { get; set; }
    public string PublisherName { get; set; } = string.Empty;
    public List<string> Authors { get; set; } = new();
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
}

public class BookDetailDto
{
    private long _categoryId;
    private string _categoryName = string.Empty;
    private long _publisherId;
    private string _publisherName = string.Empty;

    public long Id { get; set; }
    public long BookId { get => Id; set { if (value > 0) Id = value; } }
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public int PublicationYear { get; set; }
    public string? Edition { get; set; }
    public string Language { get; set; } = "en";
    public int? PageCount { get; set; }
    public string? Description { get; set; }

    public CategoryDto? Category { get; set; }
    public PublisherDto? Publisher { get; set; }

    public long CategoryId
    {
        get => _categoryId > 0 ? _categoryId : (Category?.Id ?? 0);
        set => _categoryId = value;
    }

    public string CategoryName
    {
        get => !string.IsNullOrWhiteSpace(_categoryName) ? _categoryName : (Category?.Name ?? string.Empty);
        set => _categoryName = value;
    }

    public long PublisherId
    {
        get => _publisherId > 0 ? _publisherId : (Publisher?.Id ?? 0);
        set => _publisherId = value;
    }

    public string PublisherName
    {
        get => !string.IsNullOrWhiteSpace(_publisherName) ? _publisherName : (Publisher?.Name ?? string.Empty);
        set => _publisherName = value;
    }

    public List<AuthorDto> Authors { get; set; } = new();
    public List<CopyDto> Copies { get; set; } = new();
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int PendingReservations { get; set; }
}

public class CopyDto
{
    public long Id { get; set; }
    public long CopyId { get => Id; set { if (value > 0) Id = value; } }
    public long BookId { get; set; }
    public string CopyCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ConditionNote { get; set; }
    public string? ShelfLocation { get; set; }
}

public class AuthorDto
{
    public long Id { get; set; }
    public long AuthorId { get => Id; set { if (value > 0) Id = value; } }

    [Required(ErrorMessage = "Author name is required.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public string FullName
    {
        get => Name;
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                Name = value;
            }
        }
    }
}

public class PublisherDto
{
    public long Id { get; set; }
    public long PublisherId { get => Id; set { if (value > 0) Id = value; } }

    [Required(ErrorMessage = "Publisher name is required.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;
}

public class CategoryDto
{
    public long Id { get; set; }
    public long CategoryId { get => Id; set { if (value > 0) Id = value; } }

    [Required(ErrorMessage = "Category name is required.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}

public class BookUpsertModel
{
    public long? Id { get; set; }

    [Required(ErrorMessage = "ISBN-13 is required.")]
    [StringLength(17, MinimumLength = 13, ErrorMessage = "ISBN-13 must be 13 digits (hyphens optional).")]
    [RegularExpression(@"^97[89]([\- ]?[0-9]){10}$", ErrorMessage = "ISBN must be a valid 13-digit ISBN-13 (starting with 978 or 979).")]
    public string Isbn { get; set; } = string.Empty;

    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [Range(1450, 2100, ErrorMessage = "Publication year must be between 1450 and 2100.")]
    public int PublicationYear { get; set; } = DateTime.UtcNow.Year;

    [Required(ErrorMessage = "Category is required.")]
    [Range(1, long.MaxValue, ErrorMessage = "Category is required.")]
    public long CategoryId { get; set; }

    [Required(ErrorMessage = "Publisher is required.")]
    [Range(1, long.MaxValue, ErrorMessage = "Publisher is required.")]
    public long PublisherId { get; set; }

    [Required(ErrorMessage = "Select at least one author.")]
    [MinLength(1, ErrorMessage = "Select at least one author.")]
    public List<long> AuthorIds { get; set; } = new();
}

public class CreateCopyModel
{
    [Required(ErrorMessage = "Copy code is required.")]
    [StringLength(30, MinimumLength = 4, ErrorMessage = "Copy code must be between 4 and 30 characters.")]
    [RegularExpression(@"^[A-Za-z0-9\-]{4,30}$", ErrorMessage = "Copy code may only contain letters, numbers, and hyphens.")]
    public string CopyCode { get; set; } = string.Empty;

    [Required]
    public string Status { get; set; } = "AVAILABLE";

    [MaxLength(50)]
    public string? ShelfLocation { get; set; }
}

public class UpdateCopyStatusModel
{
    [Required]
    public string Status { get; set; } = "AVAILABLE";

    [MaxLength(255)]
    public string? Reason { get; set; }
}

public class BookListViewModel
{
    public PagedResult<BookSummaryDto> Result { get; set; } = new();
    public List<CategoryDto> Categories { get; set; } = new();
    public List<PublisherDto> Publishers { get; set; } = new();
    public string? Query { get; set; }
    public long? CategoryId { get; set; }
    public long? PublisherId { get; set; }
    public bool AvailableOnly { get; set; }
    public string SortBy { get; set; } = "title";
    public string SortDir { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? ErrorMessage { get; set; }
}

public class BookFormViewModel
{
    public BookUpsertModel Form { get; set; } = new();
    public List<CategoryDto> Categories { get; set; } = new();
    public List<PublisherDto> Publishers { get; set; } = new();
    public List<AuthorDto> Authors { get; set; } = new();
}
