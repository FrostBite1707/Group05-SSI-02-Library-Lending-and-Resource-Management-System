namespace LibraryManagement.Web.Models;

/// <summary>
/// Pagination envelope supporting Backend PagedResponse (page 0-based, size, totalItems, totalPages)
/// as well as pageSize alias.
/// </summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int Size { get; set; } = 10;

    public int PageSize
    {
        get => Size;
        set => Size = value > 0 ? value : Size;
    }

    public long TotalItems { get; set; }
    public int TotalPages { get; set; }
}
