using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Web.Models;

public class BookSummaryDto
{
    public int Id { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int PublicationYear { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int PublisherId { get; set; }
    public string PublisherName { get; set; } = string.Empty;
    public List<string> Authors { get; set; } = new();
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
}

public class BookDetailDto : BookSummaryDto
{
    public List<AuthorDto> AuthorDetails { get; set; } = new();
    public List<CopyDto> Copies { get; set; } = new();
}

public class CopyDto
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public string CopyCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class AuthorDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Author name is required.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;
}

public class PublisherDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Publisher name is required.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;
}

public class CategoryDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}

public class BookUpsertModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "ISBN is required.")]
    [StringLength(17, MinimumLength = 10, ErrorMessage = "ISBN must be between 10 and 17 characters.")]
    [RegularExpression(@"^(97[89]([\- ]?[0-9]){10}|([0-9][\- ]?){9}[0-9Xx])$", ErrorMessage = "Invalid ISBN-10 or ISBN-13 format.")]
    public string Isbn { get; set; } = string.Empty;

    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [Range(1450, 2100, ErrorMessage = "Publication year must be between 1450 and 2100.")]
    public int PublicationYear { get; set; } = DateTime.UtcNow.Year;

    [Required(ErrorMessage = "Category is required.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Publisher is required.")]
    public int PublisherId { get; set; }

    [Required(ErrorMessage = "Select at least one author.")]
    [MinLength(1, ErrorMessage = "Select at least one author.")]
    public List<int> AuthorIds { get; set; } = new();
}

public class CreateCopyModel
{
    [Required(ErrorMessage = "Copy code is required.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Copy code must be between 3 and 50 characters.")]
    public string CopyCode { get; set; } = string.Empty;

    [Required]
    public string Status { get; set; } = "Available";
}

public class UpdateCopyStatusModel
{
    [Required]
    public string Status { get; set; } = "Available";
}

public class BookListViewModel
{
    public PagedResult<BookSummaryDto> Result { get; set; } = new();
    public List<CategoryDto> Categories { get; set; } = new();
    public List<PublisherDto> Publishers { get; set; } = new();
    public string? Query { get; set; }
    public int? CategoryId { get; set; }
    public int? PublisherId { get; set; }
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
