using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services;

public interface IXmlCatalogService
{
    Task<XmlCatalogImportResponse> ImportCatalogAsync(Stream xmlStream, long actorUserId, CancellationToken ct = default);
    Task<byte[]> ExportCatalogAsync(CancellationToken ct = default);
}

public partial class XmlCatalogService : IXmlCatalogService
{
    public const string CatalogNamespace = "urn:ssi02:library-catalog:v1";
    private const int MaxXmlBytes = 10 * 1024 * 1024;

    private readonly LibraryDbContext _db;
    private readonly string _xsdPath;
    private readonly Lazy<XmlSchemaSet> _schemaSet;

    [GeneratedRegex(@"^[0-9]{13}$")]
    private static partial Regex Isbn13DigitsRegex();

    [GeneratedRegex(@"^[0-9]{9}[0-9Xx]$")]
    private static partial Regex Isbn10CompactRegex();

    [GeneratedRegex(@"^[A-Z0-9-]{4,30}$")]
    private static partial Regex DbCopyCodeRegex();

    public XmlCatalogService(LibraryDbContext db, IWebHostEnvironment environment)
    {
        _db = db;
        _xsdPath = ResolveXsdPath(environment);
        _schemaSet = new Lazy<XmlSchemaSet>(LoadSchemaSet);
    }

    public async Task<XmlCatalogImportResponse> ImportCatalogAsync(
        Stream xmlStream,
        long actorUserId,
        CancellationToken ct = default)
    {
        if (xmlStream is null)
        {
            throw ApiException.BadRequest("XML_FILE_REQUIRED", "An XML payload is required.");
        }

        using var buffer = new MemoryStream();
        await CopyBoundedAsync(xmlStream, buffer, MaxXmlBytes, ct);
        if (buffer.Length == 0)
        {
            throw ApiException.BadRequest("EMPTY_XML_PAYLOAD", "The uploaded XML file is empty.");
        }

        // Step 1: Validate XML against XSD before touching the database or opening a transaction.
        buffer.Position = 0;
        var xsdErrors = ValidateAgainstSchema(buffer);
        if (xsdErrors.Count > 0)
        {
            throw new CatalogXmlValidationException(xsdErrors);
        }

        // Step 2: Parse XML into normalized domain records.
        buffer.Position = 0;
        var parsedPublications = ParseCatalogDocument(buffer);

        // Step 3: Validate business constraints and persist atomically inside a serializable transaction.
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var seenBatchCopyCodes = new HashSet<string>(StringComparer.Ordinal);
            var batchCopyCodes = new List<string>();

            foreach (var pub in parsedPublications)
            {
                foreach (var copy in pub.Copies)
                {
                    if (!seenBatchCopyCodes.Add(copy.CopyCode))
                    {
                        throw ApiException.Conflict(
                            "DUPLICATE_COPY_CODE",
                            $"Duplicate copy code '{copy.CopyCode}' found in the XML payload. Transaction rolled back with no changes.");
                    }

                    batchCopyCodes.Add(copy.CopyCode);
                }
            }

            var existingCopyCodes = await _db.Copies
                .AsNoTracking()
                .Where(c => batchCopyCodes.Contains(c.CopyCode))
                .Select(c => c.CopyCode)
                .ToListAsync(ct);

            if (existingCopyCodes.Count > 0)
            {
                throw ApiException.Conflict(
                    "DUPLICATE_COPY_CODE",
                    $"Copy code '{existingCopyCodes[0]}' already exists in the database. Transaction rolled back with no changes.");
            }

            var categoryNamesLower = parsedPublications
                .Select(p => p.CategoryName.ToLowerInvariant())
                .Distinct()
                .ToList();
            var publisherNamesLower = parsedPublications
                .Select(p => p.PublisherName.ToLowerInvariant())
                .Distinct()
                .ToList();
            var authorNamesLower = parsedPublications
                .SelectMany(p => p.Authors)
                .Select(a => a.ToLowerInvariant())
                .Distinct()
                .ToList();
            var isbns = parsedPublications
                .Select(p => p.NormalizedIsbn)
                .Distinct()
                .ToList();

            var categories = (await _db.Categories
                    .Where(c => categoryNamesLower.Contains(c.Name.ToLower()))
                    .ToListAsync(ct))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var publishers = (await _db.Publishers
                    .Where(p => publisherNamesLower.Contains(p.Name.ToLower()))
                    .ToListAsync(ct))
                .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var authors = (await _db.Authors
                    .Where(a => authorNamesLower.Contains(a.FullName.ToLower()))
                    .ToListAsync(ct))
                .GroupBy(a => a.FullName, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var books = (await _db.Books
                    .Where(b => isbns.Contains(b.Isbn))
                    .ToListAsync(ct))
                .ToDictionary(b => b.Isbn, StringComparer.Ordinal);

            var now = DateTime.UtcNow;
            var acquiredDate = DateOnly.FromDateTime(now);
            var booksCreated = 0;
            var copiesCreated = 0;

            foreach (var pub in parsedPublications)
            {
                if (!categories.TryGetValue(pub.CategoryName, out var category))
                {
                    category = new Category { Name = pub.CategoryName };
                    _db.Categories.Add(category);
                    categories[pub.CategoryName] = category;
                }

                if (!publishers.TryGetValue(pub.PublisherName, out var publisher))
                {
                    publisher = new Publisher { Name = pub.PublisherName };
                    _db.Publishers.Add(publisher);
                    publishers[pub.PublisherName] = publisher;
                }

                if (!books.TryGetValue(pub.NormalizedIsbn, out var book))
                {
                    book = new Book
                    {
                        Isbn = pub.NormalizedIsbn,
                        Title = pub.Title,
                        Category = category,
                        Publisher = publisher,
                        PublicationYear = pub.Year,
                        Language = "en",
                        CreatedAt = now,
                        CreatedBy = actorUserId
                    };

                    var distinctAuthors = pub.Authors
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    for (var i = 0; i < distinctAuthors.Count; i++)
                    {
                        var authorName = distinctAuthors[i];
                        if (!authors.TryGetValue(authorName, out var author))
                        {
                            author = new Author { FullName = authorName };
                            _db.Authors.Add(author);
                            authors[authorName] = author;
                        }

                        book.BookAuthors.Add(new BookAuthor
                        {
                            Author = author,
                            AuthorOrder = (short)(i + 1)
                        });
                    }

                    _db.Books.Add(book);
                    books[pub.NormalizedIsbn] = book;
                    booksCreated++;
                }

                foreach (var copyItem in pub.Copies)
                {
                    _db.Copies.Add(new Copy
                    {
                        Book = book,
                        CopyCode = copyItem.CopyCode,
                        Status = copyItem.Status,
                        AcquiredDate = acquiredDate,
                        UpdatedAt = now
                    });
                    copiesCreated++;
                }
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return new XmlCatalogImportResponse
            {
                PublicationsProcessed = parsedPublications.Count,
                BooksCreated = booksCreated,
                CopiesCreated = copiesCreated,
                Message = $"Successfully imported {parsedPublications.Count} publication(s) ({booksCreated} book(s) created, {copiesCreated} copy/copies created)."
            };
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<byte[]> ExportCatalogAsync(CancellationToken ct = default)
    {
        var books = await _db.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Publisher)
            .Include(b => b.BookAuthors)
                .ThenInclude(ba => ba.Author)
            .Include(b => b.Copies)
            .Where(b => b.Copies.Any() && b.BookAuthors.Any())
            .OrderBy(b => b.Title)
            .ThenBy(b => b.BookId)
            .ToListAsync(ct);

        using var ms = new MemoryStream();
        var writerSettings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            Indent = true,
            Async = true
        };

        await using (var writer = XmlWriter.Create(ms, writerSettings))
        {
            await writer.WriteStartDocumentAsync();
            await writer.WriteStartElementAsync(null, "LibraryCatalog", CatalogNamespace);
            await writer.WriteAttributeStringAsync(
                null,
                "exportedAt",
                null,
                DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"));

            foreach (var book in books)
            {
                await writer.WriteStartElementAsync(null, "Publication", CatalogNamespace);

                await writer.WriteElementStringAsync(null, "ISBN", CatalogNamespace, book.Isbn);
                await writer.WriteElementStringAsync(null, "Title", CatalogNamespace, book.Title);

                await writer.WriteStartElementAsync(null, "Authors", CatalogNamespace);
                foreach (var bookAuthor in book.BookAuthors.OrderBy(ba => ba.AuthorOrder))
                {
                    await writer.WriteElementStringAsync(
                        null,
                        "Author",
                        CatalogNamespace,
                        bookAuthor.Author.FullName);
                }
                await writer.WriteEndElementAsync(); // Authors

                await writer.WriteElementStringAsync(null, "Category", CatalogNamespace, book.Category.Name);
                await writer.WriteElementStringAsync(null, "Publisher", CatalogNamespace, book.Publisher.Name);
                await writer.WriteElementStringAsync(
                    null,
                    "Year",
                    CatalogNamespace,
                    Math.Clamp((int)book.PublicationYear, 1450, 2100).ToString());

                await writer.WriteStartElementAsync(null, "Copies", CatalogNamespace);
                foreach (var copy in book.Copies.OrderBy(c => c.CopyCode))
                {
                    await writer.WriteStartElementAsync(null, "Copy", CatalogNamespace);
                    await writer.WriteAttributeStringAsync(null, "code", null, copy.CopyCode);
                    await writer.WriteAttributeStringAsync(null, "status", null, MapDbStatusToXml(copy.Status));
                    await writer.WriteEndElementAsync();
                }
                await writer.WriteEndElementAsync(); // Copies

                await writer.WriteEndElementAsync(); // Publication
            }

            await writer.WriteEndElementAsync(); // LibraryCatalog
            await writer.WriteEndDocumentAsync();
            await writer.FlushAsync();
        }

        return ms.ToArray();
    }

    private List<XmlValidationErrorDto> ValidateAgainstSchema(Stream xmlStream)
    {
        var errors = new List<XmlValidationErrorDto>();
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            ValidationType = ValidationType.Schema,
            ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings
                | XmlSchemaValidationFlags.ProcessIdentityConstraints
        };
        settings.Schemas.Add(_schemaSet.Value);
        settings.ValidationEventHandler += (_, args) =>
        {
            errors.Add(new XmlValidationErrorDto
            {
                Line = args.Exception?.LineNumber ?? 0,
                Column = args.Exception?.LinePosition ?? 0,
                Severity = args.Severity.ToString(),
                Message = args.Message
            });
        };

        string? rootLocalName = null;
        string? rootNamespace = null;

        try
        {
            using var reader = XmlReader.Create(xmlStream, settings);
            while (reader.Read())
            {
                if (rootLocalName is null && reader.NodeType == XmlNodeType.Element)
                {
                    rootLocalName = reader.LocalName;
                    rootNamespace = reader.NamespaceURI;
                }
            }
        }
        catch (XmlException ex)
        {
            errors.Add(new XmlValidationErrorDto
            {
                Line = ex.LineNumber,
                Column = ex.LinePosition,
                Severity = "Error",
                Message = ex.Message
            });
        }

        if (errors.Count == 0 &&
            (!string.Equals(rootLocalName, "LibraryCatalog", StringComparison.Ordinal) ||
             !string.Equals(rootNamespace, CatalogNamespace, StringComparison.Ordinal)))
        {
            errors.Add(new XmlValidationErrorDto
            {
                Line = 1,
                Column = 1,
                Severity = "Error",
                Message = $"Root element must be <LibraryCatalog xmlns=\"{CatalogNamespace}\">."
            });
        }

        return errors;
    }

    private static List<ParsedPublication> ParseCatalogDocument(Stream xmlStream)
    {
        var readerSettings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        using var reader = XmlReader.Create(xmlStream, readerSettings);
        var doc = XDocument.Load(reader, LoadOptions.SetLineInfo);
        XNamespace ns = CatalogNamespace;

        var root = doc.Root;
        if (root is null || root.Name != ns + "LibraryCatalog")
        {
            throw new CatalogXmlValidationException(
            [
                new XmlValidationErrorDto
                {
                    Line = 1,
                    Column = 1,
                    Severity = "Error",
                    Message = $"Root element must be <LibraryCatalog xmlns=\"{CatalogNamespace}\">."
                }
            ]);
        }

        var publications = new List<ParsedPublication>();
        foreach (var pubEl in root.Elements(ns + "Publication"))
        {
            var rawIsbn = pubEl.Element(ns + "ISBN")?.Value ?? string.Empty;
            var normalizedIsbn = NormalizeToIsbn13(rawIsbn);

            var title = (pubEl.Element(ns + "Title")?.Value ?? string.Empty).Trim();
            if (title.Length == 0 || title.Length > 255)
            {
                throw ApiException.BadRequest("INVALID_TITLE", $"Book title '{title}' must be between 1 and 255 characters.");
            }

            var authorNames = pubEl.Element(ns + "Authors")?
                .Elements(ns + "Author")
                .Select(a => a.Value.Trim())
                .Where(a => a.Length > 0)
                .ToList() ?? [];

            if (authorNames.Count == 0 || authorNames.Any(a => a.Length > 150))
            {
                throw ApiException.BadRequest("INVALID_AUTHOR", "Each author name must be between 1 and 150 characters.");
            }

            var categoryName = (pubEl.Element(ns + "Category")?.Value ?? string.Empty).Trim();
            if (categoryName.Length == 0 || categoryName.Length > 100)
            {
                throw ApiException.BadRequest("INVALID_CATEGORY", $"Category '{categoryName}' must be between 1 and 100 characters.");
            }

            var publisherName = (pubEl.Element(ns + "Publisher")?.Value ?? string.Empty).Trim();
            if (publisherName.Length == 0 || publisherName.Length > 150)
            {
                throw ApiException.BadRequest("INVALID_PUBLISHER", $"Publisher '{publisherName}' must be between 1 and 150 characters.");
            }

            var yearText = (pubEl.Element(ns + "Year")?.Value ?? string.Empty).Trim();
            if (!short.TryParse(yearText, out var year) || year < 1450 || year > 2100)
            {
                throw ApiException.BadRequest("INVALID_YEAR", $"Publication year '{yearText}' must be between 1450 and 2100.");
            }

            var copies = new List<ParsedCopy>();
            foreach (var copyEl in pubEl.Element(ns + "Copies")?.Elements(ns + "Copy") ?? [])
            {
                var rawCode = copyEl.Attribute("code")?.Value ?? string.Empty;
                var normalizedCode = rawCode.Trim().ToUpperInvariant();
                if (!DbCopyCodeRegex().IsMatch(normalizedCode))
                {
                    throw ApiException.BadRequest(
                        "INVALID_COPY_CODE",
                        $"Copy code '{rawCode}' is incompatible with database constraints (must be 4-30 characters of A-Z, 0-9, or '-').");
                }

                var rawStatus = copyEl.Attribute("status")?.Value ?? string.Empty;
                var status = MapXmlStatusToDb(rawStatus);

                copies.Add(new ParsedCopy(normalizedCode, status));
            }

            if (copies.Count == 0)
            {
                throw ApiException.BadRequest("INVALID_COPIES", $"Publication '{title}' must contain at least one copy.");
            }

            publications.Add(new ParsedPublication(
                normalizedIsbn,
                title,
                authorNames,
                categoryName,
                publisherName,
                year,
                copies));
        }

        return publications;
    }

    public static string NormalizeToIsbn13(string rawIsbn)
    {
        var compact = rawIsbn.Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Trim();

        if (Isbn13DigitsRegex().IsMatch(compact))
        {
            return compact;
        }

        if (Isbn10CompactRegex().IsMatch(compact))
        {
            var body12 = "978" + compact[..9];
            var sum = 0;
            for (var i = 0; i < 12; i++)
            {
                var digit = body12[i] - '0';
                sum += i % 2 == 0 ? digit : digit * 3;
            }

            var checkDigit = (10 - (sum % 10)) % 10;
            return body12 + checkDigit.ToString();
        }

        throw ApiException.BadRequest(
            "INVALID_ISBN",
            $"ISBN '{rawIsbn}' cannot be normalized to a valid 13-digit ISBN required by the database.");
    }

    public static CopyStatus MapXmlStatusToDb(string xmlStatus) => xmlStatus switch
    {
        "Available" => CopyStatus.AVAILABLE,
        "Loaned" => CopyStatus.ON_LOAN,
        "Reserved" => CopyStatus.ON_HOLD,
        "Damaged" => CopyStatus.DAMAGED,
        "Lost" => CopyStatus.LOST,
        "Inactive" => CopyStatus.WITHDRAWN,
        _ => throw ApiException.BadRequest("INVALID_COPY_STATUS", $"Unsupported XML copy status '{xmlStatus}'.")
    };

    public static string MapDbStatusToXml(CopyStatus status) => status switch
    {
        CopyStatus.AVAILABLE => "Available",
        CopyStatus.ON_LOAN => "Loaned",
        CopyStatus.ON_HOLD => "Reserved",
        CopyStatus.DAMAGED => "Damaged",
        CopyStatus.LOST => "Lost",
        CopyStatus.WITHDRAWN => "Inactive",
        _ => "Inactive"
    };

    private XmlSchemaSet LoadSchemaSet()
    {
        if (!File.Exists(_xsdPath))
        {
            throw new FileNotFoundException($"XML schema file not found at '{_xsdPath}'.", _xsdPath);
        }

        var schemaSet = new XmlSchemaSet { XmlResolver = null };
        var readerSettings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        using var schemaReader = XmlReader.Create(_xsdPath, readerSettings);
        schemaSet.Add(CatalogNamespace, schemaReader);
        schemaSet.Compile();
        return schemaSet;
    }

    private static string ResolveXsdPath(IWebHostEnvironment environment)
    {
        var outputPath = Path.Combine(AppContext.BaseDirectory, "Schemas", "library-catalog.xsd");
        if (File.Exists(outputPath))
        {
            return outputPath;
        }

        var contentPath = Path.Combine(environment.ContentRootPath, "Schemas", "library-catalog.xsd");
        if (File.Exists(contentPath))
        {
            return contentPath;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), "Schemas", "library-catalog.xsd");
    }

    private static async Task CopyBoundedAsync(Stream source, MemoryStream destination, int maxBytes, CancellationToken ct)
    {
        var buffer = new byte[81920];
        long totalRead = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0)
        {
            totalRead += read;
            if (totalRead > maxBytes)
            {
                throw ApiException.BadRequest("XML_PAYLOAD_TOO_LARGE", $"XML payload exceeds maximum allowed size of {maxBytes / (1024 * 1024)} MB.");
            }

            await destination.WriteAsync(buffer.AsMemory(0, read), ct);
        }
    }

    private sealed record ParsedPublication(
        string NormalizedIsbn,
        string Title,
        IReadOnlyList<string> Authors,
        string CategoryName,
        string PublisherName,
        short Year,
        IReadOnlyList<ParsedCopy> Copies);

    private sealed record ParsedCopy(string CopyCode, CopyStatus Status);
}
