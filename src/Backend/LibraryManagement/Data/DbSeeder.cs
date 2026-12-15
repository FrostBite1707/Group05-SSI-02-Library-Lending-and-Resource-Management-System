using System.Globalization;
using System.Text.RegularExpressions;
using LibraryManagement.Data;
using LibraryManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;

namespace LibraryManagement.Data;

public static partial class DbSeeder
{
    private const string CsvFileName = "google_books_dataset.csv";
    private const int BatchSize = 500;

    public static async Task SeedAsync(IServiceProvider serviceProvider, ILogger logger)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        try
        {
            if (!await db.Database.CanConnectAsync())
            {
                logger.LogInformation("Database not reachable during startup; skipping seeding.");
                return;
            }

            await SeedRolesAsync(db);
            await SeedMembershipTypesAsync(db);
            await SeedAdminUserAsync(db, passwordHasher);
            await SeedBooksFromCsvAsync(db, scope.ServiceProvider, logger);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Database seeding skipped or failed (ensure migrations have been applied).");
        }
    }

    private static async Task SeedRolesAsync(LibraryDbContext db)
    {
        var requiredRoles = new[]
        {
            new Role { RoleName = nameof(RoleName.ADMINISTRATOR), Description = "Full system administration access" },
            new Role { RoleName = nameof(RoleName.LIBRARIAN), Description = "Catalogue, reader, lending, returns, and payment operations" },
            new Role { RoleName = nameof(RoleName.READER), Description = "Catalogue search, self-reservations, and own loans/renewals" },
            new Role { RoleName = nameof(RoleName.LIBRARY_MANAGER), Description = "Reporting, oversight, and penalty waiver approval" }
        };

        var existingNames = await db.Roles
            .Select(r => r.RoleName)
            .ToListAsync();

        var missing = requiredRoles
            .Where(r => !existingNames.Contains(r.RoleName))
            .ToList();

        if (missing.Count > 0)
        {
            db.Roles.AddRange(missing);
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedMembershipTypesAsync(LibraryDbContext db)
    {
        if (await db.MembershipTypes.AnyAsync())
        {
            return;
        }

        db.MembershipTypes.AddRange(
            new MembershipType
            {
                Name = "Standard",
                MaxActiveLoans = 5,
                LoanDays = 14,
                MaxRenewals = 2,
                RenewalDays = 7,
                MaxReservations = 3,
                FinePerDay = 1.00m,
                MaxFinePerLoan = 25.00m,
                AnnualFee = 20.00m,
                BlockThreshold = 10.00m
            },
            new MembershipType
            {
                Name = "Student",
                MaxActiveLoans = 8,
                LoanDays = 21,
                MaxRenewals = 3,
                RenewalDays = 7,
                MaxReservations = 5,
                FinePerDay = 0.50m,
                MaxFinePerLoan = 15.00m,
                AnnualFee = 10.00m,
                BlockThreshold = 15.00m
            },
            new MembershipType
            {
                Name = "Premium",
                MaxActiveLoans = 12,
                LoanDays = 30,
                MaxRenewals = 3,
                RenewalDays = 14,
                MaxReservations = 8,
                FinePerDay = 0.50m,
                MaxFinePerLoan = 20.00m,
                AnnualFee = 50.00m,
                BlockThreshold = 25.00m
            });

        await db.SaveChangesAsync();
    }

    private static async Task SeedAdminUserAsync(LibraryDbContext db, IPasswordHasher<User> passwordHasher)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var adminRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleName == nameof(RoleName.ADMINISTRATOR));
        if (adminRole is null)
        {
            return;
        }

        var admin = new User
        {
            RoleId = adminRole.RoleId,
            Username = "admin",
            FullName = "System Administrator",
            Email = "admin@library.local",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin@1234");

        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Seeds books and related publishers, categories, and authors from <see cref="CsvFileName"/> when the books table is empty.
    /// </summary>
    private static async Task SeedBooksFromCsvAsync(LibraryDbContext db, IServiceProvider serviceProvider, ILogger logger)
    {
        if (await db.Books.AnyAsync())
        {
            return;
        }

        var csvPath = ResolveCsvPath(serviceProvider);
        if (csvPath is null)
        {
            logger.LogInformation("CSV dataset '{CsvFileName}' not found; skipping book seeding.", CsvFileName);
            return;
        }

        var createdByUserId = await db.Users
            .OrderByDescending(u => u.Username == "admin")
            .Select(u => (long?)u.UserId)
            .FirstOrDefaultAsync();

        if (createdByUserId is null)
        {
            logger.LogWarning("No user found in database to assign as CreatedBy; skipping book seeding.");
            return;
        }

        var records = ParseBookCsvRows(csvPath);
        if (records.Count == 0)
        {
            logger.LogWarning("No valid book records found in '{CsvPath}'.", csvPath);
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var previousAutoDetect = db.ChangeTracker.AutoDetectChangesEnabled;

        try
        {
            var publisherMap = await EnsureLookupAsync(
                db,
                db.Publishers,
                records.Select(r => r.Publisher),
                p => p.Name,
                p => p.PublisherId,
                name => new Publisher { Name = name });

            var categoryMap = await EnsureLookupAsync(
                db,
                db.Categories,
                records.Select(r => r.Category),
                c => c.Name,
                c => c.CategoryId,
                name => new Category { Name = name });

            var authorMap = await EnsureLookupAsync(
                db,
                db.Authors,
                records.SelectMany(r => r.Authors),
                a => a.FullName,
                a => a.AuthorId,
                name => new Author { FullName = name });

            db.ChangeTracker.AutoDetectChangesEnabled = false;
            var now = DateTime.UtcNow;

            for (var offset = 0; offset < records.Count; offset += BatchSize)
            {
                var batch = records.Skip(offset).Take(BatchSize);
                var books = new List<Book>(BatchSize);

                foreach (var record in batch)
                {
                    var book = new Book
                    {
                        Isbn = record.Isbn,
                        Title = record.Title,
                        Subtitle = record.Subtitle,
                        PublisherId = publisherMap[record.Publisher],
                        CategoryId = categoryMap[record.Category],
                        PublicationYear = record.PublicationYear,
                        Language = record.Language,
                        PageCount = record.PageCount,
                        Description = record.Description,
                        CreatedAt = now,
                        CreatedBy = createdByUserId.Value
                    };

                    for (var i = 0; i < record.Authors.Count; i++)
                    {
                        book.BookAuthors.Add(new BookAuthor
                        {
                            AuthorId = authorMap[record.Authors[i]],
                            AuthorOrder = (short)(i + 1)
                        });
                    }

                    books.Add(book);
                }

                db.Books.AddRange(books);
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
            }

            await transaction.CommitAsync();
            logger.LogInformation(
                "Seeded {BookCount} books, {PublisherCount} publishers, {CategoryCount} categories, and {AuthorCount} authors from '{CsvFileName}'.",
                records.Count,
                publisherMap.Count,
                categoryMap.Count,
                authorMap.Count,
                CsvFileName);
        }
        finally
        {
            db.ChangeTracker.AutoDetectChangesEnabled = previousAutoDetect;
        }
    }

    private static string? ResolveCsvPath(IServiceProvider serviceProvider)
    {
        var env = serviceProvider.GetService<IHostEnvironment>();
        var candidates = new[]
        {
            env is not null ? Path.Combine(env.ContentRootPath, CsvFileName) : null,
            Path.Combine(AppContext.BaseDirectory, CsvFileName)
        };

        return candidates.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path));
    }

    private static async Task<Dictionary<string, long>> EnsureLookupAsync<TEntity>(
        LibraryDbContext db,
        DbSet<TEntity> dbSet,
        IEnumerable<string> rawNames,
        Func<TEntity, string> getName,
        Func<TEntity, long> getId,
        Func<string, TEntity> createEntity) where TEntity : class
    {
        var existing = await dbSet.AsNoTracking().ToListAsync();
        var map = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        foreach (var entity in existing)
        {
            map.TryAdd(getName(entity), getId(entity));
        }

        var missingEntities = new List<TEntity>();
        var seenMissing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in rawNames)
        {
            if (!map.ContainsKey(name) && seenMissing.Add(name))
            {
                missingEntities.Add(createEntity(name));
            }
        }

        if (missingEntities.Count > 0)
        {
            dbSet.AddRange(missingEntities);
            await db.SaveChangesAsync();

            foreach (var entity in missingEntities)
            {
                map.TryAdd(getName(entity), getId(entity));
            }

            db.ChangeTracker.Clear();
        }

        return map;
    }

    private static List<CsvBookRecord> ParseBookCsvRows(string csvPath)
    {
        using var parser = new TextFieldParser(csvPath)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");

        if (parser.EndOfData)
        {
            return [];
        }

        var headers = parser.ReadFields();
        if (headers is null)
        {
            return [];
        }

        var colIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Length; i++)
        {
            colIndex.TryAdd(headers[i].Trim(), i);
        }

        var seenIsbns = new HashSet<string>(StringComparer.Ordinal);
        var results = new List<CsvBookRecord>();

        while (!parser.EndOfData)
        {
            string[]? fields;
            try
            {
                fields = parser.ReadFields();
            }
            catch (MalformedLineException)
            {
                continue;
            }

            if (fields is null)
            {
                continue;
            }

            var isbn = GetField(fields, colIndex, "isbn", "isbn_13");
            if (!Isbn13Regex().IsMatch(isbn) || !seenIsbns.Add(isbn))
            {
                continue;
            }

            var title = Truncate(GetField(fields, colIndex, "title"), 255);
            if (string.IsNullOrEmpty(title))
            {
                continue;
            }

            if (!TryParsePublicationYear(GetField(fields, colIndex, "publication_year", "published_date"), out var year))
            {
                continue;
            }

            var subtitle = NullIfEmpty(Truncate(GetField(fields, colIndex, "subtitle"), 255));
            var publisher = Truncate(GetField(fields, colIndex, "publisher"), 150);
            if (string.IsNullOrEmpty(publisher))
            {
                publisher = "Unknown Publisher";
            }

            var category = Truncate(GetField(fields, colIndex, "categories"), 100);
            if (string.IsNullOrEmpty(category))
            {
                category = "Uncategorized";
            }

            var language = NormalizeLanguage(GetField(fields, colIndex, "language"));
            var pageCount = ParsePositiveInt(GetField(fields, colIndex, "page_count"));
            var description = NullIfEmpty(GetField(fields, colIndex, "description"));
            var authors = ParseAuthors(GetField(fields, colIndex, "authors"));

            results.Add(new CsvBookRecord(
                isbn,
                title,
                subtitle,
                publisher,
                category,
                year,
                language,
                pageCount,
                description,
                authors));
        }

        return results;
    }

    private static string GetField(string[] fields, Dictionary<string, int> colIndex, params string[] names)
    {
        foreach (var name in names)
        {
            if (colIndex.TryGetValue(name, out var idx) && idx < fields.Length)
            {
                return fields[idx].Trim();
            }
        }

        return string.Empty;
    }

    private static bool TryParsePublicationYear(string raw, out short year)
    {
        year = 0;
        var match = FourDigitYearRegex().Match(raw);
        if (!match.Success || !short.TryParse(match.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
        {
            return false;
        }

        if (parsed is < 1000 or > 2100)
        {
            return false;
        }

        year = parsed;
        return true;
    }

    private static string NormalizeLanguage(string raw)
    {
        var match = TwoLetterLanguageRegex().Match(raw.ToLowerInvariant());
        return match.Success ? match.Value : "en";
    }

    private static int? ParsePositiveInt(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return null;
        }

        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var numeric) &&
            numeric >= 1 && numeric <= int.MaxValue)
        {
            return (int)numeric;
        }

        return null;
    }

    private static List<string> ParseAuthors(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        var authors = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var normalized = Truncate(part, 150);
            if (!string.IsNullOrEmpty(normalized) && seen.Add(normalized))
            {
                authors.Add(normalized);
            }
        }

        return authors;
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength].TrimEnd();

    private static string? NullIfEmpty(string value) =>
        string.IsNullOrEmpty(value) ? null : value;

    [GeneratedRegex(@"^[0-9]{13}$")]
    private static partial Regex Isbn13Regex();

    [GeneratedRegex(@"^\d{4}")]
    private static partial Regex FourDigitYearRegex();

    [GeneratedRegex(@"^[a-z]{2}")]
    private static partial Regex TwoLetterLanguageRegex();

    private sealed record CsvBookRecord(
        string Isbn,
        string Title,
        string? Subtitle,
        string Publisher,
        string Category,
        short PublicationYear,
        string Language,
        int? PageCount,
        string? Description,
        List<string> Authors);
}

