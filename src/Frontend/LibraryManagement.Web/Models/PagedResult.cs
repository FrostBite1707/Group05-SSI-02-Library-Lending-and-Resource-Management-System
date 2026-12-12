namespace LibraryManagement.Web.Models;

/// <summary>
/// Standard pagination envelope matching docs/api-contract.md.
/// </summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
}
