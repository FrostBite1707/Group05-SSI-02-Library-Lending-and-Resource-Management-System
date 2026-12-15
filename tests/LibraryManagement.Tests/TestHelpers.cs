using LibraryManagement.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;

namespace LibraryManagement.Tests;

internal static class TestHelpers
{
    public const string TestJwtSecret = "IntegrationTestJwtSecretKey_AtLeast32Chars!";

    public static LibraryDbContext CreateInMemoryDbContext(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase(dbName ?? $"LibraryTestDb_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new LibraryDbContext(options);
    }

    public static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "schemas")) &&
                Directory.Exists(Path.Combine(dir.FullName, "src")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    public static IWebHostEnvironment CreateApiWebHostEnvironment()
    {
        var repoRoot = FindRepositoryRoot();
        var apiRoot = Path.Combine(repoRoot, "src", "Backend", "LibraryManagement");
        return new TestWebHostEnvironment(apiRoot);
    }

    public static void AssertNoUtf8Bom(byte[] bytes)
    {
        var hasBom = bytes.Length >= 3 &&
            bytes[0] == 0xEF &&
            bytes[1] == 0xBB &&
            bytes[2] == 0xBF;
        Assert.False(hasBom, "Payload must not include a UTF-8 BOM.");
    }

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public TestWebHostEnvironment(string contentRootPath)
        {
            ContentRootPath = contentRootPath;
            ContentRootFileProvider = new PhysicalFileProvider(contentRootPath);
            WebRootPath = contentRootPath;
            WebRootFileProvider = new NullFileProvider();
        }

        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "LibraryManagement";
        public string WebRootPath { get; set; }
        public IFileProvider WebRootFileProvider { get; set; }
        public string ContentRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; }
    }
}

public sealed class LibraryApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LibraryApiIntegrationDb_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Jwt:Secret", TestHelpers.TestJwtSecret);
        builder.UseSetting("Seed:DemoData", "false");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<LibraryDbContext>>();
            services.RemoveAll<DbContextOptions<LibraryDbContext>>();
            services.RemoveAll<DbContextOptions>();

            services.AddDbContext<LibraryDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        });
    }
}
