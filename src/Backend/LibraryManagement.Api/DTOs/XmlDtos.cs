namespace LibraryManagement.DTOs;

public class XmlCatalogImportResponse
{
    public int PublicationsProcessed { get; set; }
    public int BooksCreated { get; set; }
    public int CopiesCreated { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class XmlValidationErrorDto
{
    public int Line { get; set; }
    public int Column { get; set; }
    public string Severity { get; set; } = "Error";
    public string Message { get; set; } = string.Empty;
}

public class XmlValidationErrorResponse
{
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public int Status { get; set; } = StatusCodes.Status400BadRequest;
    public string Title { get; set; } = "XML Validation Failed";
    public string Code { get; set; } = "XML_VALIDATION_FAILED";
    public string Detail { get; set; } = string.Empty;

    public string Message
    {
        get => Detail;
        set => Detail = value;
    }

    public string Path { get; set; } = string.Empty;
    public IReadOnlyList<XmlValidationErrorDto> Errors { get; set; } = Array.Empty<XmlValidationErrorDto>();
}

public sealed class CatalogXmlValidationException : Exception
{
    public IReadOnlyList<XmlValidationErrorDto> Errors { get; }

    public CatalogXmlValidationException(IReadOnlyList<XmlValidationErrorDto> errors)
        : base("XML document failed XSD schema validation (no database changes were made).")
    {
        Errors = errors;
    }
}
