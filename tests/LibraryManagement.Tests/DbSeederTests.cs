using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace LibraryManagement.Tests;

[CollectionDefinition("EnvironmentVariableTests", DisableParallelization = true)]
public sealed class EnvironmentVariableTestCollection;

[Collection("EnvironmentVariableTests")]
public class DbSeederTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static ServiceProvider BuildSeederServiceProvider(
        string dbName,
        IDictionary<string, string?> configValues,
        string environmentName = "Development")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<IHostEnvironment>(new StubHostEnvironment(environmentName));
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddDbContext<LibraryDbContext>(options =>
            options.UseInMemoryDatabase(dbName)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

        return services.BuildServiceProvider();
    }

    [Theory]
    [InlineData("false")]
    [InlineData("FALSE")]
    [InlineData("False")]
    public async Task SeedAsync_WhenSeedDemoDataFalseWithoutBootstrap_SeedsReferenceDataOnlyAndZeroUsers(string seedDemoValue)
    {
        var prevSeed = Environment.GetEnvironmentVariable("SEED_DEMO_DATA");
        var prevUser = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_USERNAME");
        var prevEmail = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL");
        var prevPass = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD");

        try
        {
            Environment.SetEnvironmentVariable("SEED_DEMO_DATA", seedDemoValue);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_USERNAME", null);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL", null);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD", null);

            await using var sp = BuildSeederServiceProvider(
                $"DbSeederNoDemo_{Guid.NewGuid():N}",
                new Dictionary<string, string?>
                {
                    ["Seed:CatalogCsv"] = "false"
                });

            await DbSeeder.SeedAsync(sp, NullLogger.Instance);

            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

            Assert.Equal(4, await db.Roles.CountAsync());
            Assert.Equal(3, await db.MembershipTypes.CountAsync());
            Assert.Equal(0, await db.Users.CountAsync());
            Assert.Equal(0, await db.Readers.CountAsync());
            Assert.Equal(0, await db.Loans.CountAsync());
            Assert.Equal(0, await db.Reservations.CountAsync());
            Assert.Equal(0, await db.Penalties.CountAsync());
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEED_DEMO_DATA", prevSeed);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_USERNAME", prevUser);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL", prevEmail);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD", prevPass);
        }
    }

    [Fact]
    public async Task SeedAsync_WhenSeedDemoDataFalseWithBootstrapEnvVars_SeedsOnlyBootstrapAdminWithVerifiablePassword()
    {
        var prevSeed = Environment.GetEnvironmentVariable("SEED_DEMO_DATA");
        var prevUser = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_USERNAME");
        var prevEmail = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL");
        var prevPass = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD");

        const string testUsername = "prod_admin_test";
        const string testEmail = "prod_admin_test@example.com";
        const string testPassword = "TestBootstrapAdmin@2026!";

        try
        {
            Environment.SetEnvironmentVariable("SEED_DEMO_DATA", "FALSE");
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_USERNAME", testUsername);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL", testEmail);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD", testPassword);

            await using var sp = BuildSeederServiceProvider(
                $"DbSeederBootstrap_{Guid.NewGuid():N}",
                new Dictionary<string, string?>
                {
                    ["Seed:CatalogCsv"] = "false"
                });

            await DbSeeder.SeedAsync(sp, NullLogger.Instance);
            await DbSeeder.SeedAsync(sp, NullLogger.Instance);

            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

            var users = await db.Users.Include(u => u.Role).ToListAsync();
            var admin = Assert.Single(users);
            Assert.Equal(testUsername, admin.Username);
            Assert.Equal(testEmail, admin.Email);
            Assert.True(admin.IsActive);
            Assert.Equal(nameof(RoleName.ADMINISTRATOR), admin.Role.RoleName);
            Assert.DoesNotContain(users, u => string.Equals(u.Username, "admin", StringComparison.OrdinalIgnoreCase));

            var verifyResult = hasher.VerifyHashedPassword(admin, admin.PasswordHash, testPassword);
            Assert.NotEqual(PasswordVerificationResult.Failed, verifyResult);

            Assert.Equal(0, await db.Readers.CountAsync());
            Assert.Equal(0, await db.Loans.CountAsync());
            Assert.Equal(0, await db.Reservations.CountAsync());
            Assert.Equal(0, await db.Penalties.CountAsync());
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEED_DEMO_DATA", prevSeed);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_USERNAME", prevUser);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL", prevEmail);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD", prevPass);
        }
    }

    [Fact]
    public async Task SeedAsync_WhenSeedDemoDataTrue_SeedsDemoUsersAndCirculationData()
    {
        var prevSeed = Environment.GetEnvironmentVariable("SEED_DEMO_DATA");
        var prevUser = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_USERNAME");
        var prevEmail = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL");
        var prevPass = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD");

        try
        {
            Environment.SetEnvironmentVariable("SEED_DEMO_DATA", null);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_USERNAME", null);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL", null);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD", null);

            await using var sp = BuildSeederServiceProvider(
                $"DbSeederDemo_{Guid.NewGuid():N}",
                new Dictionary<string, string?>
                {
                    ["Seed:DemoData"] = "true",
                    ["Seed:CatalogCsv"] = "false"
                });

            await DbSeeder.SeedAsync(sp, NullLogger.Instance);

            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

            Assert.True(await db.Users.AnyAsync(u => u.Username == "admin"));
            Assert.True(await db.Users.AnyAsync(u => u.Username == "librarian"));
            Assert.True(await db.Users.AnyAsync(u => u.Username == "manager"));
            Assert.True(await db.Users.AnyAsync(u => u.Username == "reader"));
            Assert.Equal(5, await db.Readers.CountAsync());
            Assert.Equal(11, await db.Loans.CountAsync());
            Assert.Equal(7, await db.Reservations.CountAsync());
            Assert.Equal(5, await db.Penalties.CountAsync());
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEED_DEMO_DATA", prevSeed);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_USERNAME", prevUser);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL", prevEmail);
            Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD", prevPass);
        }
    }

    [Fact]
    public async Task ApiStartup_WithSeedDemoDataFalseAndBootstrapAdmin_AllowsBootstrapLoginAndBlocksDefaultAdmin()
    {
        const string bootUser = "bootadmin";
        const string bootEmail = "bootadmin@example.com";
        const string bootPassword = "BootAdmin@2026!";

        await using var baseFactory = new LibraryApiFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:DemoData", "false");
            builder.UseSetting("Seed:CatalogCsv", "false");
            builder.UseSetting("BootstrapAdmin:Username", bootUser);
            builder.UseSetting("BootstrapAdmin:Email", bootEmail);
            builder.UseSetting("BootstrapAdmin:Password", bootPassword);
        });

        using var client = factory.CreateClient();

        var defaultLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = "admin",
            Password = "Admin@1234"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, defaultLogin.StatusCode);

        var bootLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = bootUser,
            Password = bootPassword
        });
        Assert.Equal(HttpStatusCode.OK, bootLogin.StatusCode);

        var payload = await bootLogin.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.AccessToken));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload.AccessToken);
        var meResp = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);

        using var meDoc = JsonDocument.Parse(await meResp.Content.ReadAsStringAsync());
        Assert.Equal(bootUser, meDoc.RootElement.GetProperty("username").GetString());
        Assert.Equal(nameof(RoleName.ADMINISTRATOR), meDoc.RootElement.GetProperty("roleName").GetString());
    }

    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "LibraryManagement";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
