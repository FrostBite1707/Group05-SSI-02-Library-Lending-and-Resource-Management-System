using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Models;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagement.Tests;

public class ApiIntegrationTests : IClassFixture<LibraryApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly LibraryApiFactory _factory;

    public ApiIntegrationTests(LibraryApiFactory factory)
    {
        _factory = factory;
    }

    private static async Task<(long UserId, long? ReaderId, string Username, string Password)> CreateTestUserAsync(
        LibraryApiFactory factory,
        RoleName roleName,
        bool linkReader = false)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        var role = await db.Roles.FirstAsync(r => r.RoleName == roleName.ToString());
        var unique = Guid.NewGuid().ToString("N")[..10];
        var username = $"{roleName.ToString().ToLowerInvariant()}_{unique}"[..Math.Min(30, roleName.ToString().Length + 11)];
        const string password = "Password@123";

        var user = new User
        {
            RoleId = role.RoleId,
            Username = username,
            FullName = $"Test {roleName}",
            Email = $"{username}@example.com",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        long? readerId = null;
        if (linkReader)
        {
            var reader = new Reader
            {
                UserId = user.UserId,
                CardNumber = $"LIB-{unique.ToUpperInvariant()}",
                FullName = user.FullName,
                Email = user.Email,
                Status = ReaderStatus.ACTIVE,
                RegisteredAt = DateTime.UtcNow
            };
            db.Readers.Add(reader);
            await db.SaveChangesAsync();
            readerId = reader.ReaderId;
        }

        return (user.UserId, readerId, username, password);
    }

    private static async Task<string> LoginAndGetTokenAsync(HttpClient client, string username, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = username,
            Password = password
        });
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.AccessToken));
        return payload.AccessToken;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("too-short-secret")]
    [InlineData("ReplaceWithAStrongAtLeast32CharSecret!")]
    public void JwtTokenService_ResolveSecret_RejectsMissingShortOrPlaceholderSecrets(string? secretValue)
    {
        var previousEnv = Environment.GetEnvironmentVariable("JWT_SECRET");
        try
        {
            Environment.SetEnvironmentVariable("JWT_SECRET", null);

            var values = new Dictionary<string, string?>();
            if (secretValue is not null)
            {
                values["Jwt:Secret"] = secretValue;
                values["Jwt:SecretKey"] = secretValue;
            }

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(values)
                .Build();

            Assert.Throws<InvalidOperationException>(() => JwtTokenService.ResolveSecret(config));
        }
        finally
        {
            Environment.SetEnvironmentVariable("JWT_SECRET", previousEnv);
        }
    }

    [Fact]
    public void JwtTokenService_ResolveSecret_AcceptsValidConfiguredOrEnvSecret()
    {
        var previousEnv = Environment.GetEnvironmentVariable("JWT_SECRET");
        try
        {
            Environment.SetEnvironmentVariable("JWT_SECRET", "EnvVarJwtSecretKey_AtLeast32CharsLong!");
            var emptyConfig = new ConfigurationBuilder().Build();
            Assert.Equal("EnvVarJwtSecretKey_AtLeast32CharsLong!", JwtTokenService.ResolveSecret(emptyConfig));

            var explicitConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:SecretKey"] = "ConfigJwtSecretKey_AtLeast32CharsLong!"
                })
                .Build();
            Assert.Equal("ConfigJwtSecretKey_AtLeast32CharsLong!", JwtTokenService.ResolveSecret(explicitConfig));
        }
        finally
        {
            Environment.SetEnvironmentVariable("JWT_SECRET", previousEnv);
        }
    }

    [Fact]
    public async Task HealthEndpoints_Return200Healthy()
    {
        using var client = _factory.CreateClient();

        var health = await client.GetAsync("/health");
        var apiHealth = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, apiHealth.StatusCode);

        using var doc = JsonDocument.Parse(await apiHealth.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Login_ReturnsDualTokenAndUserContractFields_IncludingReaderId()
    {
        using var client = _factory.CreateClient();
        var (userId, readerId, username, password) = await CreateTestUserAsync(_factory, RoleName.READER, linkReader: true);

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = username,
            Password = password
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        var accessToken = root.GetProperty("accessToken").GetString();
        var token = root.GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.Equal(accessToken, token);

        var userEl = root.GetProperty("user");
        Assert.Equal(userId, userEl.GetProperty("userId").GetInt64());
        Assert.Equal(userId, userEl.GetProperty("id").GetInt64());
        Assert.Equal("READER", userEl.GetProperty("roleName").GetString());
        Assert.Equal("READER", userEl.GetProperty("role").GetString());
        Assert.Equal(readerId!.Value, userEl.GetProperty("readerId").GetInt64());
    }

    [Fact]
    public async Task JwtBearerOnTokenValidated_RejectsDeactivatedUserAndRoleChangesWith401()
    {
        using var client = _factory.CreateClient();
        var (userId, _, username, password) = await CreateTestUserAsync(_factory, RoleName.LIBRARIAN);
        var token = await LoginAndGetTokenAsync(client, username, password);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var okMe = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, okMe.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var user = await db.Users.FirstAsync(u => u.UserId == userId);
            user.IsActive = false;
            await db.SaveChangesAsync();
        }

        var disabledMe = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, disabledMe.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var user = await db.Users.FirstAsync(u => u.UserId == userId);
            var readerRole = await db.Roles.FirstAsync(r => r.RoleName == nameof(RoleName.READER));
            user.IsActive = true;
            user.RoleId = readerRole.RoleId;
            await db.SaveChangesAsync();
        }

        var staleRoleMe = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, staleRoleMe.StatusCode);
    }

    [Fact]
    public async Task ReportsAndXmlEndpoints_EnforceRbacAcrossRoles()
    {
        using var client = _factory.CreateClient();

        // Unauthenticated -> 401
        foreach (var getPath in new[]
        {
            "/api/reports/dashboard",
            "/api/reports/popular-titles",
            "/api/reports/inactive-items",
            "/api/reports/drill-down?dimension=active",
            "/api/reports/export?format=csv",
            "/api/xml/catalog/export"
        })
        {
            var unauth = await client.GetAsync(getPath);
            Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);
        }

        using (var unauthXmlContent = new StringContent("<LibraryCatalog xmlns=\"urn:ssi02:library-catalog:v1\" />", Encoding.UTF8, "application/xml"))
        {
            var unauthImport = await client.PostAsync("/api/xml/catalog/import", unauthXmlContent);
            Assert.Equal(HttpStatusCode.Unauthorized, unauthImport.StatusCode);
        }

        // READER -> 403 on all reports and XML import/export
        var (_, _, readerUser, readerPass) = await CreateTestUserAsync(_factory, RoleName.READER);
        var readerToken = await LoginAndGetTokenAsync(client, readerUser, readerPass);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readerToken);

        foreach (var path in new[]
        {
            "/api/reports/dashboard",
            "/api/reports/popular-titles",
            "/api/reports/inactive-items",
            "/api/reports/drill-down?dimension=active",
            "/api/reports/export?format=csv",
            "/api/xml/catalog/export"
        })
        {
            var forbidden = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        }

        using (var readerXmlContent = new StringContent("<LibraryCatalog xmlns=\"urn:ssi02:library-catalog:v1\" />", Encoding.UTF8, "application/xml"))
        {
            var readerImport = await client.PostAsync("/api/xml/catalog/import", readerXmlContent);
            Assert.Equal(HttpStatusCode.Forbidden, readerImport.StatusCode);
        }

        // LIBRARY_MANAGER -> 200 on reports and XML export, 403 on XML import
        var (_, _, mgrUser, mgrPass) = await CreateTestUserAsync(_factory, RoleName.LIBRARY_MANAGER);
        var mgrToken = await LoginAndGetTokenAsync(client, mgrUser, mgrPass);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", mgrToken);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/reports/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/reports/drill-down?dimension=active")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/xml/catalog/export")).StatusCode);

        using (var mgrXmlContent = new StringContent("<LibraryCatalog xmlns=\"urn:ssi02:library-catalog:v1\" />", Encoding.UTF8, "application/xml"))
        {
            var mgrImport = await client.PostAsync("/api/xml/catalog/import", mgrXmlContent);
            Assert.Equal(HttpStatusCode.Forbidden, mgrImport.StatusCode);
        }
    }

    [Fact]
    public async Task XmlCatalogHttpEndpoints_ValidateErrorsCamelCaseRejectXxeHandleConflictAndExportNoBom()
    {
        using var client = _factory.CreateClient();
        var (_, _, libUser, libPass) = await CreateTestUserAsync(_factory, RoleName.LIBRARIAN);
        var libToken = await LoginAndGetTokenAsync(client, libUser, libPass);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", libToken);

        var repoRoot = TestHelpers.FindRepositoryRoot();
        var invalidSchemaXml = await File.ReadAllBytesAsync(Path.Combine(repoRoot, "samples", "xml", "catalog-invalid-schema.xml"));

        // 400 with camelCase errors[] via multipart/form-data
        using (var form = new MultipartFormDataContent())
        {
            var fileContent = new ByteArrayContent(invalidSchemaXml);
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml");
            form.Add(fileContent, "file", "catalog-invalid-schema.xml");

            var badSchemaResp = await client.PostAsync("/api/xml/catalog/import", form);
            Assert.Equal(HttpStatusCode.BadRequest, badSchemaResp.StatusCode);

            using var doc = JsonDocument.Parse(await badSchemaResp.Content.ReadAsStringAsync());
            Assert.Equal("XML_VALIDATION_FAILED", doc.RootElement.GetProperty("code").GetString());
            var errors = doc.RootElement.GetProperty("errors");
            Assert.True(errors.GetArrayLength() >= 2);
            foreach (var err in errors.EnumerateArray())
            {
                Assert.True(err.GetProperty("line").GetInt32() > 0);
                Assert.True(err.GetProperty("column").GetInt32() > 0);
                Assert.False(string.IsNullOrWhiteSpace(err.GetProperty("severity").GetString()));
                Assert.False(string.IsNullOrWhiteSpace(err.GetProperty("message").GetString()));
            }
        }

        // 400 on XXE/DTD payload via raw application/xml
        const string xxeXml = """
            <?xml version="1.0" encoding="utf-8"?>
            <!DOCTYPE LibraryCatalog [ <!ENTITY xxe SYSTEM "file:///etc/passwd"> ]>
            <LibraryCatalog xmlns="urn:ssi02:library-catalog:v1" />
            """;
        using (var xxeContent = new StringContent(xxeXml, Encoding.UTF8, "application/xml"))
        {
            var xxeResp = await client.PostAsync("/api/xml/catalog/import", xxeContent);
            Assert.Equal(HttpStatusCode.BadRequest, xxeResp.StatusCode);
            using var doc = JsonDocument.Parse(await xxeResp.Content.ReadAsStringAsync());
            Assert.Equal("XML_VALIDATION_FAILED", doc.RootElement.GetProperty("code").GetString());
        }

        // 409 on duplicate copy code in catalog-invalid-business.xml
        var invalidBizXml = await File.ReadAllBytesAsync(Path.Combine(repoRoot, "samples", "xml", "catalog-invalid-business.xml"));
        using (var conflictContent = new ByteArrayContent(invalidBizXml))
        {
            conflictContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml");
            var conflictResp = await client.PostAsync("/api/xml/catalog/import", conflictContent);
            Assert.Equal(HttpStatusCode.Conflict, conflictResp.StatusCode);

            using var doc = JsonDocument.Parse(await conflictResp.Content.ReadAsStringAsync());
            Assert.Equal("DUPLICATE_COPY_CODE", doc.RootElement.GetProperty("code").GetString());
        }

        // 200 on valid XML import + export without UTF-8 BOM
        var uniqueCode = $"COPY-{Guid.NewGuid():N}"[..15].ToUpperInvariant();
        var validXml = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <LibraryCatalog xmlns="{XmlCatalogService.CatalogNamespace}">
              <Publication>
                <ISBN>978-0132350884</ISBN>
                <Title>Integration Test Book</Title>
                <Authors><Author>Robert C. Martin</Author></Authors>
                <Category>Software Engineering</Category>
                <Publisher>Prentice Hall</Publisher>
                <Year>2008</Year>
                <Copies><Copy code="{uniqueCode}" status="Available" /></Copies>
              </Publication>
            </LibraryCatalog>
            """;
        using (var okContent = new StringContent(validXml, Encoding.UTF8, "application/xml"))
        {
            var okResp = await client.PostAsync("/api/xml/catalog/import", okContent);
            Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
        }

        var exportResp = await client.GetAsync("/api/xml/catalog/export");
        Assert.Equal(HttpStatusCode.OK, exportResp.StatusCode);
        var exportBytes = await exportResp.Content.ReadAsByteArrayAsync();
        TestHelpers.AssertNoUtf8Bom(exportBytes);
        Assert.Contains(uniqueCode, Encoding.UTF8.GetString(exportBytes));
    }

    [Fact]
    public async Task Tv1Controllers_ExposeApiPrefix_AndCorsAllowsConfiguredOrigin()
    {
        using var client = _factory.CreateClient();

        // /api/* prefix active on TV1 controllers (401 auth challenge, not 404)
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/categories")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/books")).StatusCode);

        var (_, _, user, pass) = await CreateTestUserAsync(_factory, RoleName.READER);
        var token = await LoginAndGetTokenAsync(client, user, pass);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var categoriesResp = await client.GetAsync("/api/categories");
        Assert.Equal(HttpStatusCode.OK, categoriesResp.StatusCode);
        using (var doc = JsonDocument.Parse(await categoriesResp.Content.ReadAsStringAsync()))
        {
            Assert.True(doc.RootElement.TryGetProperty("items", out _));
        }

        var booksResp = await client.GetAsync("/api/books");
        Assert.Equal(HttpStatusCode.OK, booksResp.StatusCode);
        using (var doc = JsonDocument.Parse(await booksResp.Content.ReadAsStringAsync()))
        {
            Assert.True(doc.RootElement.TryGetProperty("items", out _));
        }

        // CORS allowed origin
        using var allowedReq = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        allowedReq.Headers.Add("Origin", "http://localhost:3000");
        var allowedResp = await client.SendAsync(allowedReq);
        Assert.Equal(HttpStatusCode.OK, allowedResp.StatusCode);
        Assert.True(allowedResp.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowedHeaders));
        Assert.Contains("http://localhost:3000", allowedHeaders);

        // CORS disallowed origin
        using var deniedReq = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        deniedReq.Headers.Add("Origin", "https://untrusted.example.com");
        var deniedResp = await client.SendAsync(deniedReq);
        Assert.Equal(HttpStatusCode.OK, deniedResp.StatusCode);
        Assert.False(deniedResp.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
