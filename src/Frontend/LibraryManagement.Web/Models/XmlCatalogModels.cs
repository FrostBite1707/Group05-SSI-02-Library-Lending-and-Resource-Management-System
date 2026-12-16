namespace LibraryManagement.Web.Models;

/// <summary>
/// Response DTO returned by POST /api/xml/catalog/import.
/// </summary>
public class XmlCatalogImportResponseDto
{
    public int PublicationsProcessed { get; set; }
    public int BooksCreated { get; set; }
    public int CopiesCreated { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class XmlCatalogIndexViewModel
{
    public XmlCatalogImportResponseDto? ImportResult { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsConflictError { get; set; }
    public IReadOnlyList<ApiFieldError> ValidationErrors { get; set; } = Array.Empty<ApiFieldError>();
}
