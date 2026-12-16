using System.Globalization;
using System.Text.RegularExpressions;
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
        var configuration = scope.ServiceProvider.GetService<IConfiguration>();
        var environment = scope.ServiceProvider.GetService<IHostEnvironment>();

        if (db.Database.IsRelational())
        {
            await db.Database.MigrateAsync();
        }

        await SeedRolesAsync(db);
        await SeedMembershipTypesAsync(db);
        await SeedBootstrapAdminUserAsync(db, passwordHasher, configuration, logger);

        var seedDemoData = ResolveSeedDemoData(configuration, environment);
        if (seedDemoData)
        {
            await SeedDemoUsersAndReadersAsync(db, passwordHasher);
        }

        await SeedBooksFromCsvAsync(db, scope.ServiceProvider, configuration, logger);

        if (!seedDemoData)
        {
            logger.LogInformation("Seed:DemoData is disabled; skipping demo users and sample circulation data.");
            return;
        }

        await SeedDemoCatalogAsync(db);
        await SeedDemoCirculationDataAsync(db);
    }

    private static bool ResolveSeedDemoData(IConfiguration? configuration, IHostEnvironment? environment)
    {
        var configured = ResolveBoolSetting(configuration, "Seed:DemoData", "SEED_DEMO_DATA");
        return configured ?? (environment?.IsDevelopment() ?? false);
    }

    private static bool? ResolveBoolSetting(IConfiguration? configuration, string configKey, string envKey)
    {
        var raw = ResolveSetting(configuration, configKey, envKey);
        if (!string.IsNullOrWhiteSpace(raw) && bool.TryParse(raw.Trim(), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static string? ResolveSetting(IConfiguration? configuration, string configKey, string envKey)
    {
        var value = configuration?[configKey];
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        value = configuration?[envKey];
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        value = Environment.GetEnvironmentVariable(envKey);
        return string.IsNullOrWhiteSpace(value) ? null : value;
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

    private static async Task SeedBootstrapAdminUserAsync(
        LibraryDbContext db,
        IPasswordHasher<User> passwordHasher,
        IConfiguration? configuration,
        ILogger logger)
    {
        var username = ResolveSetting(configuration, "BootstrapAdmin:Username", "BOOTSTRAP_ADMIN_USERNAME")?.Trim();
        var email = ResolveSetting(configuration, "BootstrapAdmin:Email", "BOOTSTRAP_ADMIN_EMAIL")?.Trim();
        var password = ResolveSetting(configuration, "BootstrapAdmin:Password", "BOOTSTRAP_ADMIN_PASSWORD");

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            if (!string.IsNullOrWhiteSpace(username) ||
                !string.IsNullOrWhiteSpace(email) ||
                !string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning(
                    "Partial bootstrap admin configuration detected; BOOTSTRAP_ADMIN_USERNAME, BOOTSTRAP_ADMIN_EMAIL, and BOOTSTRAP_ADMIN_PASSWORD must all be non-empty.");
            }

            return;
        }

        var normalizedUsername = username.ToLowerInvariant();
        var normalizedEmail = email.ToLowerInvariant();
        var exists = await db.Users.AnyAsync(u =>
            u.Username.ToLower() == normalizedUsername ||
            u.Email.ToLower() == normalizedEmail);
        if (exists)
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
            Username = username,
            FullName = "System Administrator",
            Email = email,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, password);

        db.Users.Add(admin);
        await db.SaveChangesAsync();
        logger.LogInformation("Bootstrapped administrator account '{Username}'.", username);
    }

    /// <summary>
    /// Seeds books and related publishers, categories, and authors from <see cref="CsvFileName"/> when the books table is empty.
    /// </summary>
    private static async Task SeedBooksFromCsvAsync(
        LibraryDbContext db,
        IServiceProvider serviceProvider,
        IConfiguration? configuration,
        ILogger logger)
    {
        var seedCatalogCsv = ResolveBoolSetting(configuration, "Seed:CatalogCsv", "SEED_CATALOG_CSV") ?? true;
        if (!seedCatalogCsv)
        {
            logger.LogInformation("Seed:CatalogCsv is disabled; skipping CSV book seeding.");
            return;
        }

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
            .ThenByDescending(u => u.Role.RoleName == nameof(RoleName.ADMINISTRATOR))
            .ThenBy(u => u.UserId)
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

    private static async Task SeedDemoUsersAndReadersAsync(LibraryDbContext db, IPasswordHasher<User> passwordHasher)
    {
        var rolesByName = await db.Roles.ToDictionaryAsync(r => r.RoleName, StringComparer.OrdinalIgnoreCase);
        var existingUsernames = (await db.Users.Select(u => u.Username).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingEmails = (await db.Users.Select(u => u.Email).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = DateTime.UtcNow;
        var demoAccounts = new[]
        {
            (Username: "admin", FullName: "System Administrator", Email: "admin@library.local", Role: nameof(RoleName.ADMINISTRATOR), Password: "Admin@1234"),
            (Username: "librarian", FullName: "Head Librarian", Email: "librarian@library.local", Role: nameof(RoleName.LIBRARIAN), Password: "Librarian@1234"),
            (Username: "manager", FullName: "Library Manager", Email: "manager@library.local", Role: nameof(RoleName.LIBRARY_MANAGER), Password: "Manager@1234"),
            (Username: "reader", FullName: "Demo Reader", Email: "reader@library.local", Role: nameof(RoleName.READER), Password: "Reader@1234"),
            (Username: "reader2", FullName: "Minh Nguyen", Email: "reader2@library.local", Role: nameof(RoleName.READER), Password: "Reader@1234"),
            (Username: "reader3", FullName: "Linh Tran", Email: "reader3@library.local", Role: nameof(RoleName.READER), Password: "Reader@1234"),
            (Username: "reader4", FullName: "Hoang Pham", Email: "reader4@library.local", Role: nameof(RoleName.READER), Password: "Reader@1234")
        };

        var newUsers = new List<User>();
        foreach (var account in demoAccounts)
        {
            if (existingUsernames.Contains(account.Username) ||
                existingEmails.Contains(account.Email) ||
                !rolesByName.TryGetValue(account.Role, out var role))
            {
                continue;
            }

            var user = new User
            {
                RoleId = role.RoleId,
                Username = account.Username,
                FullName = account.FullName,
                Email = account.Email,
                IsActive = true,
                CreatedAt = now
            };
            user.PasswordHash = passwordHasher.HashPassword(user, account.Password);
            newUsers.Add(user);
            existingUsernames.Add(account.Username);
            existingEmails.Add(account.Email);
        }

        if (newUsers.Count > 0)
        {
            db.Users.AddRange(newUsers);
            await db.SaveChangesAsync();
        }

        var demoUsernames = demoAccounts.Select(a => a.Username).ToArray();
        var usersByUsername = await db.Users
            .Where(u => demoUsernames.Contains(u.Username))
            .ToDictionaryAsync(u => u.Username, StringComparer.OrdinalIgnoreCase);

        var staffRegistrarId = usersByUsername.GetValueOrDefault("librarian")?.UserId
            ?? usersByUsername.GetValueOrDefault("admin")?.UserId;
        var membershipTypesByName = await db.MembershipTypes.ToDictionaryAsync(mt => mt.Name, StringComparer.OrdinalIgnoreCase);
        var existingCards = (await db.Readers.Select(r => r.CardNumber).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingReaderEmails = (await db.Readers.Select(r => r.Email).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingReaderUserIds = (await db.Readers.Where(r => r.UserId != null).Select(r => r.UserId!.Value).ToListAsync())
            .ToHashSet();

        var readerSpecs = new[]
        {
            (Username: (string?)"reader", CardNumber: "LIB-2026-000001", FullName: "Demo Reader", Email: "reader@library.local", Phone: "0900000001", Address: "101 University Ave", MembershipType: "Standard", Status: ReaderStatus.ACTIVE),
            (Username: (string?)"reader2", CardNumber: "LIB-2026-000002", FullName: "Minh Nguyen", Email: "reader2@library.local", Phone: "0900000002", Address: "204 Nguyen Trai St", MembershipType: "Student", Status: ReaderStatus.ACTIVE),
            (Username: (string?)"reader3", CardNumber: "LIB-2026-000003", FullName: "Linh Tran", Email: "reader3@library.local", Phone: "0900000003", Address: "88 Le Loi Blvd", MembershipType: "Premium", Status: ReaderStatus.ACTIVE),
            (Username: (string?)"reader4", CardNumber: "LIB-2026-000004", FullName: "Hoang Pham", Email: "reader4@library.local", Phone: "0900000004", Address: "45 Tran Hung Dao St", MembershipType: "Standard", Status: ReaderStatus.ACTIVE),
            (Username: (string?)null, CardNumber: "LIB-2026-000005", FullName: "Walk-in Member", Email: "walkin5@library.local", Phone: "0900000005", Address: "12 Hai Ba Trung St", MembershipType: "Standard", Status: ReaderStatus.ACTIVE)
        };

        var addedReaders = new List<(Reader Reader, string MembershipTypeName)>();
        foreach (var spec in readerSpecs)
        {
            if (existingCards.Contains(spec.CardNumber) || existingReaderEmails.Contains(spec.Email))
            {
                continue;
            }

            long? linkedUserId = null;
            if (!string.IsNullOrWhiteSpace(spec.Username) &&
                usersByUsername.TryGetValue(spec.Username, out var linkedUser))
            {
                if (existingReaderUserIds.Contains(linkedUser.UserId))
                {
                    continue;
                }

                linkedUserId = linkedUser.UserId;
                existingReaderUserIds.Add(linkedUser.UserId);
            }

            var reader = new Reader
            {
                UserId = linkedUserId,
                CardNumber = spec.CardNumber,
                FullName = spec.FullName,
                Email = spec.Email,
                Phone = spec.Phone,
                Address = spec.Address,
                Status = spec.Status,
                RegisteredAt = now.AddMonths(-5),
                RegisteredBy = spec.Username is "reader" ? null : staffRegistrarId
            };
            db.Readers.Add(reader);
            addedReaders.Add((reader, spec.MembershipType));
        }

        if (addedReaders.Count > 0)
        {
            await db.SaveChangesAsync();

            var startDate = DateOnly.FromDateTime(now.AddMonths(-5));
            foreach (var (reader, membershipTypeName) in addedReaders)
            {
                var membershipType = membershipTypesByName.GetValueOrDefault(membershipTypeName)
                    ?? membershipTypesByName.Values.First();

                db.Memberships.Add(new Membership
                {
                    ReaderId = reader.ReaderId,
                    MembershipTypeId = membershipType.MembershipTypeId,
                    StartDate = startDate,
                    EndDate = startDate.AddYears(1),
                    Status = MembershipStatus.ACTIVE,
                    FeePaid = membershipType.AnnualFee
                });
            }

            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedDemoCatalogAsync(LibraryDbContext db)
    {
        var staffUser = await db.Users.FirstOrDefaultAsync(u => u.Username == "librarian")
            ?? await db.Users.OrderBy(u => u.UserId).FirstOrDefaultAsync();
        if (staffUser is null)
        {
            return;
        }

        var now = DateTime.UtcNow;

        var publisherSpecs = new[]
        {
            ("Prentice Hall", "USA", "https://www.pearson.com"),
            ("Addison-Wesley", "USA", "https://www.informit.com"),
            ("O'Reilly Media", "USA", "https://www.oreilly.com"),
            ("MIT Press", "USA", "https://mitpress.mit.edu"),
            ("Chilton Book Company", "USA", "https://example.org/chilton")
        };

        var publisherNames = publisherSpecs.Select(p => p.Item1).ToArray();
        var existingPublishers = (await db.Publishers
                .Where(p => publisherNames.Contains(p.Name))
                .Select(p => p.Name)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, country, website) in publisherSpecs)
        {
            if (!existingPublishers.Contains(name))
            {
                db.Publishers.Add(new Publisher { Name = name, Country = country, Website = website });
            }
        }

        var categorySpecs = new[]
        {
            ("Software Engineering", "Software design, craftsmanship, and architecture"),
            ("Databases & Systems", "Distributed systems, data engineering, and storage"),
            ("Algorithms & Theory", "Data structures, algorithms, and computer science"),
            ("Science Fiction", "Classic speculative and science fiction literature"),
            ("Mathematics", "Discrete mathematics and foundational analysis")
        };

        var categoryNames = categorySpecs.Select(c => c.Item1).ToArray();
        var existingCategories = (await db.Categories
                .Where(c => categoryNames.Contains(c.Name))
                .Select(c => c.Name)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, desc) in categorySpecs)
        {
            if (!existingCategories.Contains(name))
            {
                db.Categories.Add(new Category { Name = name, Description = desc });
            }
        }

        var authorSpecs = new[]
        {
            ("Robert C. Martin", (short)1952),
            ("Joshua Bloch", (short)1961),
            ("Erich Gamma", (short)1961),
            ("Eric Freeman", (short)1965),
            ("Martin Kleppmann", (short)1983),
            ("David Thomas", (short)1956),
            ("Eric Evans", (short)1960),
            ("Steve McConnell", (short)1962),
            ("Thomas H. Cormen", (short)1956),
            ("Frank Herbert", (short)1920),
            ("Isaac Asimov", (short)1920),
            ("Donald E. Knuth", (short)1938)
        };

        var authorNames = authorSpecs.Select(a => a.Item1).ToArray();
        var existingAuthors = (await db.Authors
                .Where(a => authorNames.Contains(a.FullName))
                .Select(a => a.FullName)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var (fullName, birthYear) in authorSpecs)
        {
            if (!existingAuthors.Contains(fullName))
            {
                db.Authors.Add(new Author { FullName = fullName, BirthYear = birthYear });
            }
        }

        await db.SaveChangesAsync();

        var publishersByName = await db.Publishers
            .Where(p => publisherNames.Contains(p.Name))
            .ToDictionaryAsync(p => p.Name, StringComparer.OrdinalIgnoreCase);
        var categoriesByName = await db.Categories
            .Where(c => categoryNames.Contains(c.Name))
            .ToDictionaryAsync(c => c.Name, StringComparer.OrdinalIgnoreCase);
        var authorsByName = await db.Authors
            .Where(a => authorNames.Contains(a.FullName))
            .ToDictionaryAsync(a => a.FullName, StringComparer.OrdinalIgnoreCase);

        var bookSpecs = new[]
        {
            (Isbn: "9780132350884", Title: "Clean Code", Subtitle: (string?)"A Handbook of Agile Software Craftsmanship", Publisher: "Prentice Hall", Category: "Software Engineering", Year: (short)2008, Pages: 464, Author: "Robert C. Martin"),
            (Isbn: "9780134685991", Title: "Effective Java", Subtitle: (string?)"Best Practices for the Java Platform", Publisher: "Addison-Wesley", Category: "Software Engineering", Year: (short)2018, Pages: 416, Author: "Joshua Bloch"),
            (Isbn: "9780201633610", Title: "Design Patterns", Subtitle: (string?)"Elements of Reusable Object-Oriented Software", Publisher: "Addison-Wesley", Category: "Software Engineering", Year: (short)1994, Pages: 395, Author: "Erich Gamma"),
            (Isbn: "9780596007126", Title: "Head First Design Patterns", Subtitle: (string?)"A Brain-Friendly Guide", Publisher: "O'Reilly Media", Category: "Software Engineering", Year: (short)2004, Pages: 694, Author: "Eric Freeman"),
            (Isbn: "9781491950357", Title: "Designing Data-Intensive Applications", Subtitle: (string?)"The Big Ideas Behind Reliable, Scalable, and Maintainable Systems", Publisher: "O'Reilly Media", Category: "Databases & Systems", Year: (short)2017, Pages: 611, Author: "Martin Kleppmann"),
            (Isbn: "9780135957059", Title: "The Pragmatic Programmer", Subtitle: (string?)"Your Journey to Mastery", Publisher: "Addison-Wesley", Category: "Software Engineering", Year: (short)2019, Pages: 352, Author: "David Thomas"),
            (Isbn: "9780321125217", Title: "Domain-Driven Design", Subtitle: (string?)"Tackling Complexity in the Heart of Software", Publisher: "Addison-Wesley", Category: "Software Engineering", Year: (short)2003, Pages: 560, Author: "Eric Evans"),
            (Isbn: "9780735619678", Title: "Code Complete", Subtitle: (string?)"A Practical Handbook of Software Construction", Publisher: "Prentice Hall", Category: "Software Engineering", Year: (short)2004, Pages: 960, Author: "Steve McConnell"),
            (Isbn: "9780262033848", Title: "Introduction to Algorithms", Subtitle: (string?)"Third Edition", Publisher: "MIT Press", Category: "Algorithms & Theory", Year: (short)2009, Pages: 1292, Author: "Thomas H. Cormen"),
            (Isbn: "9780441172719", Title: "Dune", Subtitle: (string?)null, Publisher: "Chilton Book Company", Category: "Science Fiction", Year: (short)1965, Pages: 412, Author: "Frank Herbert"),
            (Isbn: "9780553293357", Title: "Foundation", Subtitle: (string?)null, Publisher: "Chilton Book Company", Category: "Science Fiction", Year: (short)1951, Pages: 255, Author: "Isaac Asimov"),
            (Isbn: "9780201896831", Title: "The Art of Computer Programming, Vol. 1", Subtitle: (string?)"Fundamental Algorithms", Publisher: "Addison-Wesley", Category: "Mathematics", Year: (short)1997, Pages: 672, Author: "Donald E. Knuth")
        };

        var demoIsbns = bookSpecs.Select(b => b.Isbn).ToArray();
        var existingIsbns = (await db.Books
                .Where(b => demoIsbns.Contains(b.Isbn))
                .Select(b => b.Isbn)
                .ToListAsync())
            .ToHashSet(StringComparer.Ordinal);

        foreach (var spec in bookSpecs)
        {
            if (existingIsbns.Contains(spec.Isbn))
            {
                continue;
            }

            var book = new Book
            {
                Isbn = spec.Isbn,
                Title = spec.Title,
                Subtitle = spec.Subtitle,
                PublisherId = publishersByName[spec.Publisher].PublisherId,
                CategoryId = categoriesByName[spec.Category].CategoryId,
                PublicationYear = spec.Year,
                Language = "en",
                PageCount = spec.Pages,
                CreatedAt = now.AddMonths(-6),
                CreatedBy = staffUser.UserId
            };
            book.BookAuthors.Add(new BookAuthor
            {
                AuthorId = authorsByName[spec.Author].AuthorId,
                AuthorOrder = 1
            });
            db.Books.Add(book);
        }
        await db.SaveChangesAsync();

        var booksByIsbn = await db.Books
            .Where(b => demoIsbns.Contains(b.Isbn))
            .ToDictionaryAsync(b => b.Isbn, StringComparer.Ordinal);

        var copySpecs = new[]
        {
            (Isbn: "9780132350884", Code: "LIB-BK01-01", Status: CopyStatus.ON_LOAN, Shelf: "SE-A1", Price: 45.00m, Note: (string?)null),
            (Isbn: "9780132350884", Code: "LIB-BK01-02", Status: CopyStatus.AVAILABLE, Shelf: "SE-A1", Price: 45.00m, Note: (string?)null),
            (Isbn: "9780134685991", Code: "LIB-BK02-01", Status: CopyStatus.ON_LOAN, Shelf: "SE-A2", Price: 52.00m, Note: (string?)null),
            (Isbn: "9780134685991", Code: "LIB-BK02-02", Status: CopyStatus.AVAILABLE, Shelf: "SE-A2", Price: 52.00m, Note: (string?)null),
            (Isbn: "9780201633610", Code: "LIB-BK03-01", Status: CopyStatus.ON_LOAN, Shelf: "SE-B1", Price: 58.00m, Note: (string?)null),
            (Isbn: "9780201633610", Code: "LIB-BK03-02", Status: CopyStatus.ON_HOLD, Shelf: "SE-B1", Price: 58.00m, Note: (string?)null),
            (Isbn: "9780596007126", Code: "LIB-BK04-01", Status: CopyStatus.ON_LOAN, Shelf: "SE-B2", Price: 48.00m, Note: (string?)null),
            (Isbn: "9780596007126", Code: "LIB-BK04-02", Status: CopyStatus.ON_HOLD, Shelf: "SE-B2", Price: 48.00m, Note: (string?)null),
            (Isbn: "9781491950357", Code: "LIB-BK05-01", Status: CopyStatus.ON_LOAN, Shelf: "DB-A1", Price: 60.00m, Note: (string?)null),
            (Isbn: "9781491950357", Code: "LIB-BK05-02", Status: CopyStatus.DAMAGED, Shelf: "DB-A1", Price: 60.00m, Note: "Water damage on back cover"),
            (Isbn: "9780135957059", Code: "LIB-BK06-01", Status: CopyStatus.AVAILABLE, Shelf: "SE-C1", Price: 50.00m, Note: (string?)null),
            (Isbn: "9780135957059", Code: "LIB-BK06-02", Status: CopyStatus.AVAILABLE, Shelf: "SE-C1", Price: 50.00m, Note: (string?)null),
            (Isbn: "9780321125217", Code: "LIB-BK07-01", Status: CopyStatus.AVAILABLE, Shelf: "SE-C2", Price: 65.00m, Note: (string?)null),
            (Isbn: "9780321125217", Code: "LIB-BK07-02", Status: CopyStatus.WITHDRAWN, Shelf: "ARCHIVE", Price: 65.00m, Note: "Superseded edition"),
            (Isbn: "9780735619678", Code: "LIB-BK08-01", Status: CopyStatus.AVAILABLE, Shelf: "SE-D1", Price: 55.00m, Note: (string?)null),
            (Isbn: "9780735619678", Code: "LIB-BK08-02", Status: CopyStatus.DAMAGED, Shelf: "REPAIR", Price: 55.00m, Note: "Loose binding"),
            (Isbn: "9780262033848", Code: "LIB-BK09-01", Status: CopyStatus.LOST, Shelf: "ALG-A1", Price: 95.00m, Note: "Reported lost by borrower"),
            (Isbn: "9780262033848", Code: "LIB-BK09-02", Status: CopyStatus.AVAILABLE, Shelf: "ALG-A1", Price: 95.00m, Note: (string?)null),
            (Isbn: "9780441172719", Code: "LIB-BK10-01", Status: CopyStatus.AVAILABLE, Shelf: "SF-A1", Price: 22.00m, Note: (string?)null),
            (Isbn: "9780441172719", Code: "LIB-BK10-02", Status: CopyStatus.AVAILABLE, Shelf: "SF-A1", Price: 22.00m, Note: (string?)null),
            (Isbn: "9780553293357", Code: "LIB-BK11-01", Status: CopyStatus.AVAILABLE, Shelf: "SF-B1", Price: 18.00m, Note: (string?)null),
            (Isbn: "9780553293357", Code: "LIB-BK11-02", Status: CopyStatus.LOST, Shelf: "SF-B1", Price: 18.00m, Note: "Missing during audit"),
            (Isbn: "9780201896831", Code: "LIB-BK12-01", Status: CopyStatus.AVAILABLE, Shelf: "MATH-A1", Price: 75.00m, Note: (string?)null),
            (Isbn: "9780201896831", Code: "LIB-BK12-02", Status: CopyStatus.AVAILABLE, Shelf: "MATH-A1", Price: 75.00m, Note: (string?)null)
        };

        var demoCopyCodes = copySpecs.Select(c => c.Code).ToArray();
        var existingCopyCodes = (await db.Copies
                .Where(c => demoCopyCodes.Contains(c.CopyCode))
                .Select(c => c.CopyCode)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var acquired = DateOnly.FromDateTime(now.AddMonths(-6));
        foreach (var spec in copySpecs)
        {
            if (existingCopyCodes.Contains(spec.Code) || !booksByIsbn.TryGetValue(spec.Isbn, out var book))
            {
                continue;
            }

            db.Copies.Add(new Copy
            {
                BookId = book.BookId,
                CopyCode = spec.Code,
                Status = spec.Status,
                ShelfLocation = spec.Shelf,
                ConditionNote = spec.Note,
                AcquiredDate = acquired,
                Price = spec.Price,
                UpdatedAt = now
            });
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoCirculationDataAsync(LibraryDbContext db)
    {
        if (await db.Loans.AnyAsync() || await db.Reservations.AnyAsync())
        {
            return;
        }

        var librarian = await db.Users.FirstOrDefaultAsync(u => u.Username == "librarian")
            ?? await db.Users.OrderBy(u => u.UserId).FirstOrDefaultAsync();
        var manager = await db.Users.FirstOrDefaultAsync(u => u.Username == "manager") ?? librarian;
        if (librarian is null || manager is null)
        {
            return;
        }

        var demoCardNumbers = new[]
        {
            "LIB-2026-000001",
            "LIB-2026-000002",
            "LIB-2026-000003",
            "LIB-2026-000004",
            "LIB-2026-000005"
        };
        var readers = await db.Readers
            .Where(r => demoCardNumbers.Contains(r.CardNumber))
            .Include(r => r.Memberships.Where(m => m.Status == MembershipStatus.ACTIVE))
            .ToDictionaryAsync(r => r.CardNumber, StringComparer.OrdinalIgnoreCase);

        var demoCopyCodes = new[]
        {
            "LIB-BK01-01",
            "LIB-BK02-01",
            "LIB-BK03-01",
            "LIB-BK03-02",
            "LIB-BK04-01",
            "LIB-BK04-02",
            "LIB-BK05-01",
            "LIB-BK06-01",
            "LIB-BK07-01",
            "LIB-BK08-01",
            "LIB-BK08-02",
            "LIB-BK09-01"
        };
        var copies = await db.Copies
            .Where(c => demoCopyCodes.Contains(c.CopyCode))
            .ToDictionaryAsync(c => c.CopyCode, StringComparer.OrdinalIgnoreCase);

        var demoIsbns = new[]
        {
            "9780132350884",
            "9780201633610",
            "9780596007126",
            "9781491950357",
            "9780441172719"
        };
        var books = await db.Books
            .Where(b => demoIsbns.Contains(b.Isbn))
            .ToDictionaryAsync(b => b.Isbn, StringComparer.Ordinal);

        if (!readers.TryGetValue("LIB-2026-000001", out var r1) ||
            !readers.TryGetValue("LIB-2026-000002", out var r2) ||
            !readers.TryGetValue("LIB-2026-000003", out var r3) ||
            !readers.TryGetValue("LIB-2026-000004", out var r4) ||
            !readers.TryGetValue("LIB-2026-000005", out var r5))
        {
            return;
        }

        if (r1.Memberships.Count == 0 ||
            r2.Memberships.Count == 0 ||
            r3.Memberships.Count == 0 ||
            r4.Memberships.Count == 0 ||
            r5.Memberships.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        static long MembershipId(Reader reader) => reader.Memberships.First().MembershipId;

        // 1. Reservations (including 1 fulfilled reservation linked to an active loan)
        var resReadyBook3 = new Reservation
        {
            ReaderId = r3.ReaderId,
            BookId = books["9780201633610"].BookId,
            ReservedAt = now.AddDays(-4),
            Status = ReservationStatus.READY,
            AssignedCopyId = copies["LIB-BK03-02"].CopyId,
            ReadyAt = now.AddDays(-1),
            HoldExpiresAt = now.AddDays(2)
        };

        var resReadyBook4 = new Reservation
        {
            ReaderId = r2.ReaderId,
            BookId = books["9780596007126"].BookId,
            ReservedAt = now.AddDays(-3),
            Status = ReservationStatus.READY,
            AssignedCopyId = copies["LIB-BK04-02"].CopyId,
            ReadyAt = now.AddDays(-1),
            HoldExpiresAt = now.AddDays(2)
        };

        var resPendingBook5First = new Reservation
        {
            ReaderId = r1.ReaderId,
            BookId = books["9781491950357"].BookId,
            ReservedAt = now.AddDays(-2),
            QueuePosition = 1,
            Status = ReservationStatus.PENDING
        };

        var resPendingBook5Second = new Reservation
        {
            ReaderId = r5.ReaderId,
            BookId = books["9781491950357"].BookId,
            ReservedAt = now.AddDays(-1),
            QueuePosition = 2,
            Status = ReservationStatus.PENDING
        };

        var resFulfilledBook1 = new Reservation
        {
            ReaderId = r1.ReaderId,
            BookId = books["9780132350884"].BookId,
            ReservedAt = now.AddDays(-10),
            Status = ReservationStatus.FULFILLED,
            AssignedCopyId = copies["LIB-BK01-01"].CopyId,
            ReadyAt = now.AddDays(-8),
            HoldExpiresAt = now.AddDays(-5)
        };

        var resExpiredBook3 = new Reservation
        {
            ReaderId = r4.ReaderId,
            BookId = books["9780201633610"].BookId,
            ReservedAt = now.AddDays(-9),
            Status = ReservationStatus.EXPIRED,
            ReadyAt = now.AddDays(-6),
            HoldExpiresAt = now.AddDays(-3)
        };

        var resCancelledBook10 = new Reservation
        {
            ReaderId = r2.ReaderId,
            BookId = books["9780441172719"].BookId,
            ReservedAt = now.AddDays(-14),
            Status = ReservationStatus.CANCELLED,
            CancelledReason = "No longer needed"
        };

        db.Reservations.AddRange(
            resReadyBook3,
            resReadyBook4,
            resPendingBook5First,
            resPendingBook5Second,
            resFulfilledBook1,
            resExpiredBook3,
            resCancelledBook10);
        await db.SaveChangesAsync();

        // 2. Historical returned/lost loans across multiple months + open loans (active, renewed, overdue)
        // Loan 1: 4 months ago, returned on time (Book 6)
        var loan1Date = now.AddMonths(-4);
        var loan1 = new Loan
        {
            ReaderId = r1.ReaderId,
            CopyId = copies["LIB-BK06-01"].CopyId,
            MembershipId = MembershipId(r1),
            LoanDate = loan1Date,
            DueDate = DateOnly.FromDateTime(loan1Date).AddDays(14),
            Status = LoanStatus.RETURNED,
            IssuedBy = librarian.UserId
        };
        loan1.Return = new Return
        {
            ReturnDate = loan1Date.AddDays(9),
            ConditionOnReturn = ReturnCondition.GOOD,
            DaysOverdue = 0,
            ReceivedBy = librarian.UserId,
            Notes = "Returned in good condition"
        };

        // Loan 2: 3 months ago, returned 4 days late with PAID overdue penalty (Book 7)
        var loan2Date = now.AddMonths(-3);
        var loan2Due = DateOnly.FromDateTime(loan2Date).AddDays(21);
        var loan2ReturnDate = loan2Date.AddDays(25);
        var loan2 = new Loan
        {
            ReaderId = r2.ReaderId,
            CopyId = copies["LIB-BK07-01"].CopyId,
            MembershipId = MembershipId(r2),
            LoanDate = loan2Date,
            DueDate = loan2Due,
            Status = LoanStatus.RETURNED,
            IssuedBy = librarian.UserId
        };
        loan2.Return = new Return
        {
            ReturnDate = loan2ReturnDate,
            ConditionOnReturn = ReturnCondition.GOOD,
            DaysOverdue = 4,
            ReceivedBy = librarian.UserId,
            Notes = "Returned 4 days late"
        };

        // Loan 3: 2 months ago, renewed once then returned (Book 8)
        var loan3Date = now.AddMonths(-2);
        var loan3InitDue = DateOnly.FromDateTime(loan3Date).AddDays(30);
        var loan3NewDue = loan3InitDue.AddDays(14);
        var loan3 = new Loan
        {
            ReaderId = r3.ReaderId,
            CopyId = copies["LIB-BK08-01"].CopyId,
            MembershipId = MembershipId(r3),
            LoanDate = loan3Date,
            DueDate = loan3NewDue,
            RenewalCount = 1,
            Status = LoanStatus.RETURNED,
            IssuedBy = librarian.UserId
        };
        loan3.Renewals.Add(new Renewal
        {
            RenewedAt = loan3Date.AddDays(20),
            PreviousDueDate = loan3InitDue,
            NewDueDate = loan3NewDue,
            RenewalNumber = 1,
            ProcessedBy = librarian.UserId
        });
        loan3.Return = new Return
        {
            ReturnDate = loan3Date.AddDays(35),
            ConditionOnReturn = ReturnCondition.GOOD,
            DaysOverdue = 0,
            ReceivedBy = librarian.UserId
        };

        // Loan 4: 1 month ago, returned on time (Book 6)
        var loan4Date = now.AddMonths(-1);
        var loan4 = new Loan
        {
            ReaderId = r5.ReaderId,
            CopyId = copies["LIB-BK06-01"].CopyId,
            MembershipId = MembershipId(r5),
            LoanDate = loan4Date,
            DueDate = DateOnly.FromDateTime(loan4Date).AddDays(14),
            Status = LoanStatus.RETURNED,
            IssuedBy = librarian.UserId
        };
        loan4.Return = new Return
        {
            ReturnDate = loan4Date.AddDays(11),
            ConditionOnReturn = ReturnCondition.GOOD,
            DaysOverdue = 0,
            ReceivedBy = librarian.UserId
        };

        // Loan 5: 1 month ago, returned DAMAGED with WAIVED penalty (Book 8 copy 2)
        var loan5Date = now.AddMonths(-1).AddDays(-5);
        var loan5 = new Loan
        {
            ReaderId = r2.ReaderId,
            CopyId = copies["LIB-BK08-02"].CopyId,
            MembershipId = MembershipId(r2),
            LoanDate = loan5Date,
            DueDate = DateOnly.FromDateTime(loan5Date).AddDays(21),
            Status = LoanStatus.RETURNED,
            IssuedBy = librarian.UserId
        };
        loan5.Return = new Return
        {
            ReturnDate = loan5Date.AddDays(10),
            ConditionOnReturn = ReturnCondition.DAMAGED,
            DaysOverdue = 0,
            ReceivedBy = librarian.UserId,
            Notes = "Loose binding noticed on return"
        };

        // Loan 6: 2 months ago, LOST copy with UNPAID lost penalty (Book 9 copy 1)
        var loan6Date = now.AddMonths(-2);
        var loan6 = new Loan
        {
            ReaderId = r4.ReaderId,
            CopyId = copies["LIB-BK09-01"].CopyId,
            MembershipId = MembershipId(r4),
            LoanDate = loan6Date,
            DueDate = DateOnly.FromDateTime(loan6Date).AddDays(14),
            Status = LoanStatus.LOST,
            IssuedBy = librarian.UserId
        };
        loan6.Return = new Return
        {
            ReturnDate = loan6Date.AddDays(12),
            ConditionOnReturn = ReturnCondition.LOST,
            DaysOverdue = 0,
            ReceivedBy = librarian.UserId,
            Notes = "Borrower reported copy lost"
        };

        // Loan 7: Open ACTIVE loan from fulfilled reservation (Book 1 copy 1)
        var loan7Date = now.AddDays(-7);
        var loan7 = new Loan
        {
            ReaderId = r1.ReaderId,
            CopyId = copies["LIB-BK01-01"].CopyId,
            MembershipId = MembershipId(r1),
            ReservationId = resFulfilledBook1.ReservationId,
            LoanDate = loan7Date,
            DueDate = today.AddDays(7),
            Status = LoanStatus.ACTIVE,
            IssuedBy = librarian.UserId
        };

        // Loan 8: Open ACTIVE renewed loan (Book 2 copy 1)
        var loan8Date = now.AddDays(-18);
        var loan8InitDue = DateOnly.FromDateTime(loan8Date).AddDays(21);
        var loan8NewDue = loan8InitDue.AddDays(7);
        var loan8 = new Loan
        {
            ReaderId = r2.ReaderId,
            CopyId = copies["LIB-BK02-01"].CopyId,
            MembershipId = MembershipId(r2),
            LoanDate = loan8Date,
            DueDate = loan8NewDue,
            RenewalCount = 1,
            Status = LoanStatus.ACTIVE,
            IssuedBy = librarian.UserId
        };
        loan8.Renewals.Add(new Renewal
        {
            RenewedAt = now.AddDays(-2),
            PreviousDueDate = loan8InitDue,
            NewDueDate = loan8NewDue,
            RenewalNumber = 1,
            ProcessedBy = librarian.UserId
        });

        // Loan 9: Open OVERDUE active loan (Book 3 copy 1, due 6 days ago)
        var loan9Date = now.AddDays(-20);
        var loan9 = new Loan
        {
            ReaderId = r1.ReaderId,
            CopyId = copies["LIB-BK03-01"].CopyId,
            MembershipId = MembershipId(r1),
            LoanDate = loan9Date,
            DueDate = today.AddDays(-6),
            Status = LoanStatus.ACTIVE,
            IssuedBy = librarian.UserId
        };

        // Loan 10: Open OVERDUE active loan (Book 4 copy 1, due 12 days ago)
        var loan10Date = now.AddDays(-26);
        var loan10 = new Loan
        {
            ReaderId = r4.ReaderId,
            CopyId = copies["LIB-BK04-01"].CopyId,
            MembershipId = MembershipId(r4),
            LoanDate = loan10Date,
            DueDate = today.AddDays(-12),
            Status = LoanStatus.ACTIVE,
            IssuedBy = librarian.UserId
        };

        // Loan 11: Open ACTIVE loan (Book 5 copy 1)
        var loan11Date = now.AddDays(-10);
        var loan11 = new Loan
        {
            ReaderId = r3.ReaderId,
            CopyId = copies["LIB-BK05-01"].CopyId,
            MembershipId = MembershipId(r3),
            LoanDate = loan11Date,
            DueDate = today.AddDays(20),
            Status = LoanStatus.ACTIVE,
            IssuedBy = librarian.UserId
        };

        var seededLoans = new[] { loan1, loan2, loan3, loan4, loan5, loan6, loan7, loan8, loan9, loan10, loan11 };
        foreach (var seededLoan in seededLoans)
        {
            seededLoan.StatusHistory.Add(new LoanStatusHistory
            {
                FromStatus = null,
                ToStatus = nameof(LoanStatus.ACTIVE),
                ChangedAt = seededLoan.LoanDate,
                ChangedBy = seededLoan.IssuedBy,
                Note = "Seeded loan created"
            });

            var lastStatus = nameof(LoanStatus.ACTIVE);
            foreach (var renewal in seededLoan.Renewals.OrderBy(r => r.RenewalNumber))
            {
                seededLoan.StatusHistory.Add(new LoanStatusHistory
                {
                    FromStatus = lastStatus,
                    ToStatus = "RENEWED",
                    ChangedAt = renewal.RenewedAt,
                    ChangedBy = renewal.ProcessedBy,
                    Note = $"Renewal #{renewal.RenewalNumber}: extended to {renewal.NewDueDate:yyyy-MM-dd}"
                });
                lastStatus = "RENEWED";
            }

            if (seededLoan.Return is not null)
            {
                if (seededLoan.Return.DaysOverdue > 0)
                {
                    seededLoan.StatusHistory.Add(new LoanStatusHistory
                    {
                        FromStatus = lastStatus,
                        ToStatus = "OVERDUE",
                        ChangedAt = seededLoan.Return.ReturnDate.AddMilliseconds(-1),
                        ChangedBy = seededLoan.Return.ReceivedBy,
                        Note = $"Loan was {seededLoan.Return.DaysOverdue} day(s) overdue at return"
                    });
                    lastStatus = "OVERDUE";
                }

                seededLoan.StatusHistory.Add(new LoanStatusHistory
                {
                    FromStatus = lastStatus,
                    ToStatus = seededLoan.Status.ToString(),
                    ChangedAt = seededLoan.Return.ReturnDate,
                    ChangedBy = seededLoan.Return.ReceivedBy,
                    Note = seededLoan.Return.Notes ?? $"Returned in {seededLoan.Return.ConditionOnReturn} condition"
                });
            }
        }

        db.Loans.AddRange(seededLoans);
        await db.SaveChangesAsync();

        // 3. Penalties & Payments
        var penaltyPaid = new Penalty
        {
            LoanId = loan2.LoanId,
            ReaderId = r2.ReaderId,
            PenaltyType = PenaltyType.OVERDUE,
            DaysOverdue = 4,
            RateApplied = 0.50m,
            Amount = 2.00m,
            AmountPaid = 2.00m,
            Status = PenaltyStatus.PAID,
            CalculatedAt = loan2ReturnDate
        };
        penaltyPaid.Payments.Add(new Payment
        {
            Amount = 2.00m,
            PaymentMethod = PaymentMethod.CASH,
            PaymentDate = loan2ReturnDate,
            ReferenceNo = "SEED-PAY-001",
            ReceivedBy = librarian.UserId
        });

        var penaltyWaived = new Penalty
        {
            LoanId = loan5.LoanId,
            ReaderId = r2.ReaderId,
            PenaltyType = PenaltyType.DAMAGED,
            Amount = 15.00m,
            AmountPaid = 0m,
            Status = PenaltyStatus.WAIVED,
            CalculatedAt = loan5Date.AddDays(10),
            WaivedBy = manager.UserId,
            WaivedAt = loan5Date.AddDays(11),
            WaiveReason = "Minor wear covered by library maintenance policy"
        };

        var penaltyLost = new Penalty
        {
            LoanId = loan6.LoanId,
            ReaderId = r4.ReaderId,
            PenaltyType = PenaltyType.LOST,
            Amount = 95.00m,
            AmountPaid = 0m,
            Status = PenaltyStatus.UNPAID,
            CalculatedAt = loan6Date.AddDays(12)
        };

        var penaltyUnpaidOverdue = new Penalty
        {
            LoanId = loan9.LoanId,
            ReaderId = r1.ReaderId,
            PenaltyType = PenaltyType.OVERDUE,
            DaysOverdue = 6,
            RateApplied = 1.00m,
            Amount = 6.00m,
            AmountPaid = 0m,
            Status = PenaltyStatus.UNPAID,
            CalculatedAt = now.AddDays(-1)
        };

        var penaltyPartialOverdue = new Penalty
        {
            LoanId = loan10.LoanId,
            ReaderId = r4.ReaderId,
            PenaltyType = PenaltyType.OVERDUE,
            DaysOverdue = 12,
            RateApplied = 1.00m,
            Amount = 12.00m,
            AmountPaid = 5.00m,
            Status = PenaltyStatus.PARTIALLY_PAID,
            CalculatedAt = now.AddDays(-2)
        };
        penaltyPartialOverdue.Payments.Add(new Payment
        {
            Amount = 5.00m,
            PaymentMethod = PaymentMethod.CARD,
            PaymentDate = now.AddDays(-1),
            ReferenceNo = "SEED-PAY-002",
            ReceivedBy = librarian.UserId
        });

        db.Penalties.AddRange(penaltyPaid, penaltyWaived, penaltyLost, penaltyUnpaidOverdue, penaltyPartialOverdue);
        await db.SaveChangesAsync();
    }
}
