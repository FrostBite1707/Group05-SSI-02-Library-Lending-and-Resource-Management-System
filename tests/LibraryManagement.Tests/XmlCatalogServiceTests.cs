using System.Net;
using System.Text;
using System.Xml;
using System.Xml.Schema;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using LibraryManagement.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Tests;

public class XmlCatalogServiceTests
{
    private static IReadOnlyList<string> ValidateWithExternalXsd(byte[] xmlBytes, string xsdPath)
    {
        var errors = new List<string>();
        var schemaSet = new XmlSchemaSet { XmlResolver = null };
        using (var schemaReader = XmlReader.Create(
                   xsdPath,
                   new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
        {
            schemaSet.Add(XmlCatalogService.CatalogNamespace, schemaReader);
            schemaSet.Compile();
        }

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            ValidationType = ValidationType.Schema,
            ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings
                | XmlSchemaValidationFlags.ProcessIdentityConstraints,
            Schemas = schemaSet
        };
        settings.ValidationEventHandler += (_, e) => errors.Add(e.Message);

        using var ms = new MemoryStream(xmlBytes);
        using var reader = XmlReader.Create(ms, settings);
        while (reader.Read())
        {
        }

        return errors;
    }

    private static (string RootXsd, string ApiXsd) GetXsdPaths()
    {
        var repoRoot = TestHelpers.FindRepositoryRoot();
        return (
            Path.Combine(repoRoot, "schemas", "library-catalog.xsd"),
            Path.Combine(repoRoot, "src", "Backend", "LibraryManagement", "Schemas", "library-catalog.xsd"));
    }

    [Fact]
    public void XsdSchemas_RootAndBackendCopy_AreByteIdentical()
    {
        var (rootXsd, apiXsd) = GetXsdPaths();

        Assert.True(File.Exists(rootXsd), $"Missing root XSD: {rootXsd}");
        Assert.True(File.Exists(apiXsd), $"Missing backend XSD: {apiXsd}");
        Assert.Equal(File.ReadAllBytes(rootXsd), File.ReadAllBytes(apiXsd));
    }

    [Fact]
    public void W3cXsdValidation_SamplesAndEmptyCatalog_ProduceExpectedResults()
    {
        var repoRoot = TestHelpers.FindRepositoryRoot();
        var (rootXsd, apiXsd) = GetXsdPaths();

        var validBytes = File.ReadAllBytes(Path.Combine(repoRoot, "samples", "xml", "catalog-valid.xml"));
        var invalidSchemaBytes = File.ReadAllBytes(Path.Combine(repoRoot, "samples", "xml", "catalog-invalid-schema.xml"));
        var invalidBizBytes = File.ReadAllBytes(Path.Combine(repoRoot, "samples", "xml", "catalog-invalid-business.xml"));
        var emptyCatalogBytes = Encoding.UTF8.GetBytes(
            $"""<?xml version="1.0" encoding="utf-8"?><LibraryCatalog xmlns="{XmlCatalogService.CatalogNamespace}" />""");

        foreach (var xsdPath in new[] { rootXsd, apiXsd })
        {
            Assert.Empty(ValidateWithExternalXsd(validBytes, xsdPath));
            Assert.True(ValidateWithExternalXsd(invalidSchemaBytes, xsdPath).Count >= 2);
            Assert.Empty(ValidateWithExternalXsd(invalidBizBytes, xsdPath));
            Assert.Empty(ValidateWithExternalXsd(emptyCatalogBytes, xsdPath));
        }
    }

    [Theory]
    [InlineData("ABC")]
    [InlineData("COPY_01")]
    public async Task ImportCatalogAsync_RejectsInvalidCopyCodePatternAtXsdValidation(string badCopyCode)
    {
        var xml = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <LibraryCatalog xmlns="{XmlCatalogService.CatalogNamespace}" exportedAt="2026-12-09T16:00:00Z">
              <Publication>
                <ISBN>978-0132350884</ISBN>
                <Title>Valid Title</Title>
                <Authors><Author>Author Name</Author></Authors>
                <Category>Engineering</Category>
                <Publisher>Tech Press</Publisher>
                <Year>2024</Year>
                <Copies><Copy code="{badCopyCode}" status="Available" /></Copies>
              </Publication>
            </LibraryCatalog>
            """;

        var xmlBytes = Encoding.UTF8.GetBytes(xml);
        var (rootXsd, apiXsd) = GetXsdPaths();
        Assert.NotEmpty(ValidateWithExternalXsd(xmlBytes, rootXsd));
        Assert.NotEmpty(ValidateWithExternalXsd(xmlBytes, apiXsd));

        await using var db = TestHelpers.CreateInMemoryDbContext();
        var service = new XmlCatalogService(db, TestHelpers.CreateApiWebHostEnvironment());

        await using var ms = new MemoryStream(xmlBytes);
        var ex = await Assert.ThrowsAsync<CatalogXmlValidationException>(() =>
            service.ImportCatalogAsync(ms, actorUserId: 1));

        Assert.NotEmpty(ex.Errors);
        Assert.Equal(0, await db.Books.CountAsync());
        Assert.Equal(0, await db.Copies.CountAsync());
    }

    [Fact]
    public async Task ImportCatalogAsync_RejectsDtdAndXxePayload_WithZeroDbWrites()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var service = new XmlCatalogService(db, TestHelpers.CreateApiWebHostEnvironment());

        const string xxeXml = """
            <?xml version="1.0" encoding="utf-8"?>
            <!DOCTYPE LibraryCatalog [
              <!ENTITY xxe SYSTEM "file:///etc/passwd">
            ]>
            <LibraryCatalog xmlns="urn:ssi02:library-catalog:v1">
              <Publication>
                <ISBN>978-0132350884</ISBN>
                <Title>&xxe;</Title>
                <Authors><Author>Author</Author></Authors>
                <Category>Security</Category>
                <Publisher>Press</Publisher>
                <Year>2024</Year>
                <Copies><Copy code="COPY-XXE-001" status="Available" /></Copies>
              </Publication>
            </LibraryCatalog>
            """;

        await using var ms = new MemoryStream(Encoding.UTF8.GetBytes(xxeXml));
        var ex = await Assert.ThrowsAsync<CatalogXmlValidationException>(() =>
            service.ImportCatalogAsync(ms, actorUserId: 1));

        Assert.NotEmpty(ex.Errors);
        Assert.Contains(ex.Errors, e => e.Message.Contains("DTD", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(0, await db.Books.CountAsync());
        Assert.Equal(0, await db.Copies.CountAsync());
    }

    [Fact]
    public async Task ImportCatalogAsync_InvalidSchemaSample_ThrowsValidationExceptionWithZeroDbWrites()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var service = new XmlCatalogService(db, TestHelpers.CreateApiWebHostEnvironment());

        var repoRoot = TestHelpers.FindRepositoryRoot();
        var invalidSchemaPath = Path.Combine(repoRoot, "samples", "xml", "catalog-invalid-schema.xml");

        await using var fs = File.OpenRead(invalidSchemaPath);
        var ex = await Assert.ThrowsAsync<CatalogXmlValidationException>(() =>
            service.ImportCatalogAsync(fs, actorUserId: 1));

        Assert.True(ex.Errors.Count >= 2);
        Assert.All(ex.Errors, err =>
        {
            Assert.True(err.Line > 0);
            Assert.True(err.Column > 0);
            Assert.False(string.IsNullOrWhiteSpace(err.Severity));
            Assert.False(string.IsNullOrWhiteSpace(err.Message));
        });
        Assert.Equal(0, await db.Books.CountAsync());
        Assert.Equal(0, await db.Copies.CountAsync());
        Assert.Equal(0, await db.Categories.CountAsync());
        Assert.Equal(0, await db.Publishers.CountAsync());
        Assert.Equal(0, await db.Authors.CountAsync());
    }

    [Fact]
    public async Task ImportCatalogAsync_DuplicateBatchCopyCode_Throws409ConflictWithoutPersisting()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var service = new XmlCatalogService(db, TestHelpers.CreateApiWebHostEnvironment());

        var repoRoot = TestHelpers.FindRepositoryRoot();
        var invalidBizPath = Path.Combine(repoRoot, "samples", "xml", "catalog-invalid-business.xml");

        await using var fs = File.OpenRead(invalidBizPath);
        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            service.ImportCatalogAsync(fs, actorUserId: 1));

        Assert.Equal(HttpStatusCode.Conflict, ex.StatusCode);
        Assert.Equal("DUPLICATE_COPY_CODE", ex.Code);
        Assert.Equal(0, await db.Books.CountAsync());
        Assert.Equal(0, await db.Copies.CountAsync());
    }

    [Fact]
    public async Task ImportCatalogAsync_ExistingDbCopyCode_Throws409ConflictWithoutAddingNewRecords()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var service = new XmlCatalogService(db, TestHelpers.CreateApiWebHostEnvironment());

        var repoRoot = TestHelpers.FindRepositoryRoot();
        await using (var validFs = File.OpenRead(Path.Combine(repoRoot, "samples", "xml", "catalog-valid.xml")))
        {
            await service.ImportCatalogAsync(validFs, actorUserId: 1);
        }

        const string conflictingXml = """
            <?xml version="1.0" encoding="utf-8"?>
            <LibraryCatalog xmlns="urn:ssi02:library-catalog:v1">
              <Publication>
                <ISBN>978-0134757599</ISBN>
                <Title>Refactoring</Title>
                <Authors><Author>Martin Fowler</Author></Authors>
                <Category>Software Engineering</Category>
                <Publisher>Addison-Wesley</Publisher>
                <Year>2018</Year>
                <Copies>
                  <Copy code="COPY-NEW-999" status="Available" />
                  <Copy code="COPY-CC-001" status="Available" />
                </Copies>
              </Publication>
            </LibraryCatalog>
            """;

        await using var ms = new MemoryStream(Encoding.UTF8.GetBytes(conflictingXml));
        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            service.ImportCatalogAsync(ms, actorUserId: 1));

        Assert.Equal(HttpStatusCode.Conflict, ex.StatusCode);
        Assert.Equal("DUPLICATE_COPY_CODE", ex.Code);
        Assert.Equal(3, await db.Books.CountAsync());
        Assert.Equal(6, await db.Copies.CountAsync());
        Assert.False(await db.Copies.AnyAsync(c => c.CopyCode == "COPY-NEW-999"));
    }

    [Fact]
    public async Task ExportCatalogAsync_EmptyDatabase_EmitsUtf8NoBomValidXmlAndReimportsCleanly()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var service = new XmlCatalogService(db, TestHelpers.CreateApiWebHostEnvironment());

        var exportedBytes = await service.ExportCatalogAsync();
        TestHelpers.AssertNoUtf8Bom(exportedBytes);

        var (rootXsd, apiXsd) = GetXsdPaths();
        Assert.Empty(ValidateWithExternalXsd(exportedBytes, rootXsd));
        Assert.Empty(ValidateWithExternalXsd(exportedBytes, apiXsd));

        await using var importStream = new MemoryStream(exportedBytes);
        var importResult = await service.ImportCatalogAsync(importStream, actorUserId: 1);

        Assert.Equal(0, importResult.PublicationsProcessed);
        Assert.Equal(0, importResult.BooksCreated);
        Assert.Equal(0, importResult.CopiesCreated);
    }

    [Fact]
    public async Task ImportAndExportCatalogAsync_ValidSample_RoundTripsCleanlyWithUtf8NoBom()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var service = new XmlCatalogService(db, TestHelpers.CreateApiWebHostEnvironment());

        var repoRoot = TestHelpers.FindRepositoryRoot();
        var validXmlPath = Path.Combine(repoRoot, "samples", "xml", "catalog-valid.xml");

        await using (var fs = File.OpenRead(validXmlPath))
        {
            var result = await service.ImportCatalogAsync(fs, actorUserId: 1);
            Assert.Equal(3, result.PublicationsProcessed);
            Assert.Equal(3, result.BooksCreated);
            Assert.Equal(6, result.CopiesCreated);
        }

        Assert.True(await db.Books.AnyAsync(b => b.Isbn == "9780306406157"));

        var exportedBytes = await service.ExportCatalogAsync();
        TestHelpers.AssertNoUtf8Bom(exportedBytes);

        var (rootXsd, apiXsd) = GetXsdPaths();
        Assert.Empty(ValidateWithExternalXsd(exportedBytes, rootXsd));
        Assert.Empty(ValidateWithExternalXsd(exportedBytes, apiXsd));

        var exportedXml = Encoding.UTF8.GetString(exportedBytes);
        Assert.Contains("9780132350884", exportedXml);
        Assert.Contains("9780306406157", exportedXml);
        Assert.Contains("COPY-CC-001", exportedXml);

        await using var roundTripDb = TestHelpers.CreateInMemoryDbContext();
        var roundTripService = new XmlCatalogService(roundTripDb, TestHelpers.CreateApiWebHostEnvironment());
        await using var roundTripStream = new MemoryStream(exportedBytes);
        var roundTripResult = await roundTripService.ImportCatalogAsync(roundTripStream, actorUserId: 1);

        Assert.Equal(3, roundTripResult.PublicationsProcessed);
        Assert.Equal(3, roundTripResult.BooksCreated);
        Assert.Equal(6, roundTripResult.CopiesCreated);
    }

    [Theory]
    [InlineData("Available", CopyStatus.AVAILABLE)]
    [InlineData("Loaned", CopyStatus.ON_LOAN)]
    [InlineData("Reserved", CopyStatus.ON_HOLD)]
    [InlineData("Damaged", CopyStatus.DAMAGED)]
    [InlineData("Lost", CopyStatus.LOST)]
    [InlineData("Inactive", CopyStatus.WITHDRAWN)]
    public void CopyStatusMapping_RoundTripsBetweenXmlAndDb(string xmlStatus, CopyStatus dbStatus)
    {
        Assert.Equal(dbStatus, XmlCatalogService.MapXmlStatusToDb(xmlStatus));
        Assert.Equal(xmlStatus, XmlCatalogService.MapDbStatusToXml(dbStatus));
    }
}
