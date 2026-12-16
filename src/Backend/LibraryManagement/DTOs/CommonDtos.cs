using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models;

namespace LibraryManagement.DTOs;

public class PagedResponse<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Size => PageSize;
    public long TotalItems { get; set; }
    public int TotalPages { get; set; }
}

public class PagedRequest
{
    [Range(0, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int Size { get; set; } = 20;

    [Range(1, 100)]
    public int? PageSize { get; set; }

    public int EffectivePage => Page <= 0 ? 1 : Page;
    public int EffectivePageSize => PageSize ?? Size;
    public int SkipCount => (EffectivePage - 1) * EffectivePageSize;
}

public class ErrorResponse
{
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public int Status { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public IReadOnlyList<FieldError>? FieldErrors { get; set; }
}

public class FieldError
{
    public string Field { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class BookSummary
{
    public long BookId { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public IReadOnlyList<string> Authors { get; set; } = Array.Empty<string>();
}

public class CopySummary
{
    public long CopyId { get; set; }
    public long Id => CopyId;
    public long BookId { get; set; }
    public string CopyCode { get; set; } = string.Empty;
    public CopyStatus Status { get; set; }
}

public class ReaderSummary
{
    public long ReaderId { get; set; }
    public string CardNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

public class UserSummary
{
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
}

