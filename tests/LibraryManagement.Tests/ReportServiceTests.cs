using System.Net;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using LibraryManagement.Data;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using LibraryManagement.Services;

namespace LibraryManagement.Tests;

public class ReportServiceTests
{
    private sealed record ReportDates(
        DateOnly Today,
        DateOnly PrevMonthStart,
        DateOnly CurrMonthStart,
        string FromDate,
        string ToDate);

    private static ReportDates CreateDates()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var currMonthStart = new DateOnly(today.Year, today.Month, 1);
        var prevMonthStart = currMonthStart.AddMonths(-1);
        return new ReportDates(
            today,
            prevMonthStart,
            currMonthStart,
            prevMonthStart.ToString("yyyy-MM-dd"),
            today.ToString("yyyy-MM-dd"));
    }

    private static async Task<ReportDates> SeedComprehensiveScenarioAsync(LibraryDbContext db)
    {
        var dates = CreateDates();

        var role = new Role { RoleId = 1, RoleName = nameof(RoleName.LIBRARIAN) };
        var staff = new User
        {
            UserId = 1,
            RoleId = 1,
            Role = role,
            Username = "staff",
            FullName = "Staff User",
            Email = "staff@example.com",
            PasswordHash = "hash",
            IsActive = true
        };
        var mt = new MembershipType
        {
            MembershipTypeId = 1,
            Name = "Standard",
            MaxActiveLoans = 5,
            LoanDays = 14,
            MaxRenewals = 2,
            RenewalDays = 7,
            MaxReservations = 3,
            FinePerDay = 1.00m,
            MaxFinePerLoan = 25.00m
        };
        var reader = new Reader
        {
            ReaderId = 1,
            CardNumber = "LIB-0001",
            FullName = "Reader One",
            Email = "reader@example.com",
            Status = ReaderStatus.ACTIVE
        };
        var membership = new Membership
        {
            MembershipId = 1,
            ReaderId = 1,
            Reader = reader,
            MembershipTypeId = 1,
            MembershipType = mt,
            StartDate = dates.PrevMonthStart.AddMonths(-3),
            EndDate = dates.Today.AddDays(300),
            Status = MembershipStatus.ACTIVE
        };

        var pub = new Publisher { PublisherId = 1, Name = "Test Publisher" };
        var author = new Author { AuthorId = 1, FullName = "Author One" };

        var cat1 = new Category { CategoryId = 1, Name = "Software Engineering" };
        var cat2 = new Category { CategoryId = 2, Name = "Databases" };
        var catEmpty = new Category { CategoryId = 3, Name = "Philosophy" };

        var book1 = new Book
        {
            BookId = 1,
            Isbn = "9780132350884",
            Title = "Clean Code",
            PublisherId = 1,
            Publisher = pub,
            CategoryId = 1,
            Category = cat1,
            PublicationYear = 2008,
            Language = "en",
            CreatedBy = 1,
            CreatedByUser = staff
        };
        var book2 = new Book
        {
            BookId = 2,
            Isbn = "9780201633610",
            Title = "Design Patterns",
            PublisherId = 1,
            Publisher = pub,
            CategoryId = 1,
            Category = cat1,
            PublicationYear = 1994,
            Language = "en",
            CreatedBy = 1,
            CreatedByUser = staff
        };
        var book3 = new Book
        {
            BookId = 3,
            Isbn = "9781491950357",
            Title = "Designing Data-Intensive Applications",
            PublisherId = 1,
            Publisher = pub,
            CategoryId = 2,
            Category = cat2,
            PublicationYear = 2017,
            Language = "en",
            CreatedBy = 1,
            CreatedByUser = staff
        };
        var book4 = new Book
        {
            BookId = 4,
            Isbn = "9780262033848",
            Title = "Dormant Reference",
            PublisherId = 1,
            Publisher = pub,
            CategoryId = 2,
            Category = cat2,
            PublicationYear = 2009,
            Language = "en",
            CreatedBy = 1,
            CreatedByUser = staff
        };

        // Cat 1: 4 active-inventory copies (AVAILABLE, ON_LOAN, ON_LOAN, DAMAGED) + 1 LOST + 1 WITHDRAWN
        var cp1 = new Copy { CopyId = 1, BookId = 1, Book = book1, CopyCode = "CP-001", Status = CopyStatus.ON_LOAN };
        var cp2 = new Copy { CopyId = 2, BookId = 1, Book = book1, CopyCode = "CP-002", Status = CopyStatus.AVAILABLE };
        var cp3 = new Copy { CopyId = 3, BookId = 2, Book = book2, CopyCode = "CP-003", Status = CopyStatus.ON_LOAN };
        var cp4 = new Copy { CopyId = 4, BookId = 2, Book = book2, CopyCode = "CP-004", Status = CopyStatus.DAMAGED };
        var cp5 = new Copy { CopyId = 5, BookId = 2, Book = book2, CopyCode = "CP-005", Status = CopyStatus.LOST };
        var cp6 = new Copy { CopyId = 6, BookId = 1, Book = book1, CopyCode = "CP-006", Status = CopyStatus.WITHDRAWN };

        // Cat 2: 2 active-inventory copies (AVAILABLE, ON_HOLD)
        var cp7 = new Copy { CopyId = 7, BookId = 3, Book = book3, CopyCode = "CP-007", Status = CopyStatus.AVAILABLE };
        var cp8 = new Copy { CopyId = 8, BookId = 4, Book = book4, CopyCode = "CP-008", Status = CopyStatus.ON_HOLD };

        // Loan 1: Prev month day 5, open ACTIVE (non-overdue), Book 1, Cat 1
        var loan1 = new Loan
        {
            LoanId = 1,
            ReaderId = 1,
            Reader = reader,
            CopyId = 1,
            Copy = cp1,
            MembershipId = 1,
            Membership = membership,
            LoanDate = dates.PrevMonthStart.AddDays(4).ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            DueDate = dates.Today.AddDays(5),
            Status = LoanStatus.ACTIVE,
            RenewalCount = 1,
            IssuedBy = 1,
            IssuedByUser = staff
        };

        // Loan 2: Curr month day 1, open OVERDUE (ACTIVE + DueDate < Today), Book 2, Cat 1
        var loan2 = new Loan
        {
            LoanId = 2,
            ReaderId = 1,
            Reader = reader,
            CopyId = 3,
            Copy = cp3,
            MembershipId = 1,
            Membership = membership,
            LoanDate = dates.CurrMonthStart.ToDateTime(new TimeOnly(0, 30), DateTimeKind.Utc),
            DueDate = dates.Today.AddDays(-3),
            Status = LoanStatus.ACTIVE,
            RenewalCount = 0,
            IssuedBy = 1,
            IssuedByUser = staff
        };

        // Loan 3: Prev month day 2 -> day 6 (4.0 days), RETURNED, Book 1, Cat 1
        var loan3Start = dates.PrevMonthStart.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var loan3 = new Loan
        {
            LoanId = 3,
            ReaderId = 1,
            Reader = reader,
            CopyId = 2,
            Copy = cp2,
            MembershipId = 1,
            Membership = membership,
            LoanDate = loan3Start,
            DueDate = dates.PrevMonthStart.AddDays(15),
            Status = LoanStatus.RETURNED,
            IssuedBy = 1,
            IssuedByUser = staff
        };
        var return3 = new Return
        {
            ReturnId = 1,
            LoanId = 3,
            Loan = loan3,
            ReturnDate = loan3Start.AddDays(4),
            ConditionOnReturn = ReturnCondition.GOOD,
            ReceivedBy = 1,
            ReceivedByUser = staff
        };

        // Loan 4: Prev month day 10 -> day 16 (6.0 days), RETURNED, Book 3, Cat 2
        var loan4Start = dates.PrevMonthStart.AddDays(9).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var loan4 = new Loan
        {
            LoanId = 4,
            ReaderId = 1,
            Reader = reader,
            CopyId = 7,
            Copy = cp7,
            MembershipId = 1,
            Membership = membership,
            LoanDate = loan4Start,
            DueDate = dates.PrevMonthStart.AddDays(23),
            Status = LoanStatus.RETURNED,
            IssuedBy = 1,
            IssuedByUser = staff
        };
        var return4 = new Return
        {
            ReturnId = 2,
            LoanId = 4,
            Loan = loan4,
            ReturnDate = loan4Start.AddDays(6),
            ConditionOnReturn = ReturnCondition.GOOD,
            ReceivedBy = 1,
            ReceivedByUser = staff
        };

        // Loan 5: Outside period (2 months before PrevMonthStart), LOST with Return, Book 2, Cat 1
        var loan5Start = dates.PrevMonthStart.AddMonths(-2).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var loan5 = new Loan
        {
            LoanId = 5,
            ReaderId = 1,
            Reader = reader,
            CopyId = 5,
            Copy = cp5,
            MembershipId = 1,
            Membership = membership,
            LoanDate = loan5Start,
            DueDate = dates.PrevMonthStart.AddMonths(-2).AddDays(14),
            Status = LoanStatus.LOST,
            IssuedBy = 1,
            IssuedByUser = staff
        };
        var return5 = new Return
        {
            ReturnId = 3,
            LoanId = 5,
            Loan = loan5,
            ReturnDate = loan5Start.AddDays(20),
            ConditionOnReturn = ReturnCondition.LOST,
            ReceivedBy = 1,
            ReceivedByUser = staff
        };

        db.Roles.Add(role);
        db.Users.Add(staff);
        db.MembershipTypes.Add(mt);
        db.Readers.Add(reader);
        db.Memberships.Add(membership);
        db.Publishers.Add(pub);
        db.Authors.Add(author);
        db.Categories.AddRange(cat1, cat2, catEmpty);
        db.Books.AddRange(book1, book2, book3, book4);
        db.BookAuthors.AddRange(
            new BookAuthor { BookId = 1, AuthorId = 1, AuthorOrder = 1 },
            new BookAuthor { BookId = 2, AuthorId = 1, AuthorOrder = 1 },
            new BookAuthor { BookId = 3, AuthorId = 1, AuthorOrder = 1 },
            new BookAuthor { BookId = 4, AuthorId = 1, AuthorOrder = 1 });
        db.Copies.AddRange(cp1, cp2, cp3, cp4, cp5, cp6, cp7, cp8);
        db.Loans.AddRange(loan1, loan2, loan3, loan4, loan5);
        db.Returns.AddRange(return3, return4, return5);
        await db.SaveChangesAsync();

        return dates;
    }

    private static async Task SeedFormulaInjectionScenarioAsync(LibraryDbContext db)
    {
        var role = new Role { RoleId = 1, RoleName = nameof(RoleName.LIBRARIAN) };
        var staff = new User
        {
            UserId = 1,
            RoleId = 1,
            Role = role,
            Username = "staff",
            FullName = "Staff User",
            Email = "staff@example.com",
            PasswordHash = "hash",
            IsActive = true
        };
        var mt = new MembershipType
        {
            MembershipTypeId = 1,
            Name = "Standard",
            MaxActiveLoans = 5,
            LoanDays = 14,
            MaxRenewals = 2,
            RenewalDays = 7,
            MaxReservations = 3,
            FinePerDay = 1.00m
        };
        var reader = new Reader
        {
            ReaderId = 1,
            CardNumber = "LIB-0001",
            FullName = "Reader One",
            Email = "reader@example.com",
            Status = ReaderStatus.ACTIVE
        };
        var membership = new Membership
        {
            MembershipId = 1,
            ReaderId = 1,
            Reader = reader,
            MembershipTypeId = 1,
            MembershipType = mt,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-30),
            EndDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(300),
            Status = MembershipStatus.ACTIVE
        };
        var pub = new Publisher { PublisherId = 1, Name = "Test Publisher" };
        var author = new Author { AuthorId = 1, FullName = "Author One" };

        var catFormula = new Category { CategoryId = 1, Name = "=cmd|' /C calc'!A0" };
        var catLeadingSpace = new Category { CategoryId = 2, Name = "  =HYPERLINK(\"http://evil\", \"x\")" };

        var bookPlus = new Book
        {
            BookId = 1,
            Isbn = "9780132350884",
            Title = "+1+1, \"Quoted\" Title",
            PublisherId = 1,
            Publisher = pub,
            CategoryId = 1,
            Category = catFormula,
            PublicationYear = 2020,
            Language = "en",
            CreatedBy = 1,
            CreatedByUser = staff
        };
        var bookMinus = new Book
        {
            BookId = 2,
            Isbn = "9790000000018",
            Title = "-2+3",
            PublisherId = 1,
            Publisher = pub,
            CategoryId = 1,
            Category = catFormula,
            PublicationYear = 2021,
            Language = "en",
            CreatedBy = 1,
            CreatedByUser = staff
        };
        var bookAt = new Book
        {
            BookId = 3,
            Isbn = "9780201633610",
            Title = "@SUM(1,2)",
            PublisherId = 1,
            Publisher = pub,
            CategoryId = 2,
            Category = catLeadingSpace,
            PublicationYear = 2022,
            Language = "en",
            CreatedBy = 1,
            CreatedByUser = staff
        };
        var bookTab = new Book
        {
            BookId = 4,
            Isbn = "9780321125217",
            Title = "\t=1+2",
            PublisherId = 1,
            Publisher = pub,
            CategoryId = 2,
            Category = catLeadingSpace,
            PublicationYear = 2023,
            Language = "en",
            CreatedBy = 1,
            CreatedByUser = staff
        };
        var bookCr = new Book
        {
            BookId = 5,
            Isbn = "9780596007126",
            Title = "\r=1+3",
            PublisherId = 1,
            Publisher = pub,
            CategoryId = 2,
            Category = catLeadingSpace,
            PublicationYear = 2024,
            Language = "en",
            CreatedBy = 1,
            CreatedByUser = staff
        };

        var books = new[] { bookPlus, bookMinus, bookAt, bookTab, bookCr };
        var copies = books.Select((b, idx) => new Copy
        {
            CopyId = idx + 1,
            BookId = b.BookId,
            Book = b,
            CopyCode = $"CP-00{idx + 1}",
            Status = CopyStatus.ON_LOAN
        }).ToArray();

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var loans = copies.Select((c, idx) => new Loan
        {
            LoanId = idx + 1,
            ReaderId = 1,
            Reader = reader,
            CopyId = c.CopyId,
            Copy = c,
            MembershipId = 1,
            Membership = membership,
            LoanDate = now.AddDays(-1),
            DueDate = today.AddDays(10),
            Status = LoanStatus.ACTIVE,
            IssuedBy = 1,
            IssuedByUser = staff
        }).ToArray();

        db.Roles.Add(role);
        db.Users.Add(staff);
        db.MembershipTypes.Add(mt);
        db.Readers.Add(reader);
        db.Memberships.Add(membership);
        db.Publishers.Add(pub);
        db.Authors.Add(author);
        db.Categories.AddRange(catFormula, catLeadingSpace);
        db.Books.AddRange(books);
        db.Copies.AddRange(copies);
        db.Loans.AddRange(loans);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task GetDashboardAsync_ComputesAllKpisMonthlyVolumeAndCategorySummaries()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var dates = await SeedComprehensiveScenarioAsync(db);
        var service = new ReportService(db);

        var dashboard = await service.GetDashboardAsync(dates.FromDate, dates.ToDate, categoryId: null);

        Assert.Equal(2, dashboard.Kpis.ActiveLoans);
        Assert.Equal(1, dashboard.Kpis.OverdueLoans);
        Assert.Equal(2, dashboard.Kpis.AvailableCopies);
        Assert.Equal(6, dashboard.Kpis.ActiveInventoryCopies);
        Assert.Equal(33.33m, dashboard.Kpis.AvailabilityRatePercent);
        Assert.Equal(5.0, dashboard.Kpis.AverageLoanDurationDays);

        Assert.Equal(2, dashboard.MonthlyLendingVolume.Count);
        Assert.Equal($"{dates.PrevMonthStart:yyyy-MM}", dashboard.MonthlyLendingVolume[0].Month);
        Assert.Equal(3, dashboard.MonthlyLendingVolume[0].LoanCount);
        Assert.Equal($"{dates.CurrMonthStart:yyyy-MM}", dashboard.MonthlyLendingVolume[1].Month);
        Assert.Equal(1, dashboard.MonthlyLendingVolume[1].LoanCount);

        Assert.Equal(3, dashboard.GroupedByCategory.Count);
        var cat1Summary = Assert.Single(dashboard.GroupedByCategory, c => c.CategoryId == 1);
        Assert.Equal(4, cat1Summary.TotalCopies);
        Assert.Equal(1, cat1Summary.AvailableCopies);
        Assert.Equal(3, cat1Summary.LoanCount);
        Assert.Equal(1, cat1Summary.OverdueCount);

        var cat2Summary = Assert.Single(dashboard.GroupedByCategory, c => c.CategoryId == 2);
        Assert.Equal(2, cat2Summary.TotalCopies);
        Assert.Equal(1, cat2Summary.AvailableCopies);
        Assert.Equal(1, cat2Summary.LoanCount);
        Assert.Equal(0, cat2Summary.OverdueCount);

        var cat3Summary = Assert.Single(dashboard.GroupedByCategory, c => c.CategoryId == 3);
        Assert.Equal(0, cat3Summary.TotalCopies);
        Assert.Equal(0, cat3Summary.LoanCount);

        var filtered = await service.GetDashboardAsync(dates.FromDate, dates.ToDate, categoryId: 1);
        Assert.Equal(2, filtered.Kpis.ActiveLoans);
        Assert.Equal(1, filtered.Kpis.OverdueLoans);
        Assert.Equal(1, filtered.Kpis.AvailableCopies);
        Assert.Equal(4, filtered.Kpis.ActiveInventoryCopies);
        Assert.Equal(25.00m, filtered.Kpis.AvailabilityRatePercent);
        Assert.Equal(4.0, filtered.Kpis.AverageLoanDurationDays);
        Assert.Single(filtered.GroupedByCategory);
    }

    [Fact]
    public async Task GetPopularTitlesAndInactiveItems_ReturnAccurateRankingsAndFilters()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var dates = await SeedComprehensiveScenarioAsync(db);
        var service = new ReportService(db);

        var popular = await service.GetPopularTitlesAsync(dates.FromDate, dates.ToDate, categoryId: null, top: 2);
        Assert.Equal(2, popular.Count);
        Assert.Equal(1, popular[0].BookId);
        Assert.Equal(2, popular[0].BorrowCount);
        Assert.Equal(2, popular[1].BookId);
        Assert.Equal(1, popular[1].BorrowCount);

        var popularCat2 = await service.GetPopularTitlesAsync(dates.FromDate, dates.ToDate, categoryId: 2, top: 5);
        var singleCat2 = Assert.Single(popularCat2);
        Assert.Equal(3, singleCat2.BookId);
        Assert.Equal(1, singleCat2.BorrowCount);

        var inactive = await service.GetInactiveItemsAsync(dates.FromDate, dates.ToDate, categoryId: null);
        // Book 4 has 0 loans in period; Book 1 has WITHDRAWN copy; Book 2 has DAMAGED+LOST copies;
        // Book 3 has 1 loan in period and only AVAILABLE copy -> excluded.
        Assert.Equal(3, inactive.Count);
        Assert.DoesNotContain(inactive, i => i.BookId == 3);

        var book4Report = Assert.Single(inactive, i => i.BookId == 4);
        Assert.Equal(0, book4Report.LoansInPeriod);

        var book2Report = Assert.Single(inactive, i => i.BookId == 2);
        Assert.Equal(2, book2Report.InactiveOrLostCopies);
        Assert.Equal(1, book2Report.LoansInPeriod);

        var exTop = await Assert.ThrowsAsync<ApiException>(() =>
            service.GetPopularTitlesAsync(dates.FromDate, dates.ToDate, null, top: 0));
        Assert.Equal(HttpStatusCode.BadRequest, exTop.StatusCode);
        Assert.Equal("INVALID_TOP_LIMIT", exTop.Code);
    }

    [Fact]
    public async Task AllReportMethods_Throw400BadRequest_WhenFromDateIsAfterToDate()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var service = new ReportService(db);
        const string from = "2026-06-15";
        const string to = "2026-06-01";

        var tasks = new Func<Task>[]
        {
            () => service.GetDashboardAsync(from, to, null),
            () => service.GetPopularTitlesAsync(from, to, null),
            () => service.GetInactiveItemsAsync(from, to, null),
            () => service.GetDrillDownAsync("active", null, from, to, null),
            () => service.ExportReportAsync("csv", from, to, null)
        };

        foreach (var call in tasks)
        {
            var ex = await Assert.ThrowsAsync<ApiException>(call);
            Assert.Equal(HttpStatusCode.BadRequest, ex.StatusCode);
            Assert.Equal("INVALID_DATE_RANGE", ex.Code);
        }
    }

    [Fact]
    public async Task GetDrillDownAsync_AllSixDimensions_FilterProperlyAndMatchTv3LoanDtoShape()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var dates = await SeedComprehensiveScenarioAsync(db);
        var service = new ReportService(db);

        // 1. active
        var active = await service.GetDrillDownAsync("active", null, dates.FromDate, dates.ToDate, null);
        Assert.Equal(2, active.Count);
        Assert.Contains(active, l => l.Id == 1 && l.Status == "Active" && l.RenewalCount == 1);
        Assert.Contains(active, l => l.Id == 2 && l.Status == "Overdue");

        // 2. overdue
        var overdue = await service.GetDrillDownAsync("overdue", null, dates.FromDate, dates.ToDate, null);
        var overdueLoan = Assert.Single(overdue);
        Assert.Equal(2, overdueLoan.Id);
        Assert.Equal(1, overdueLoan.ReaderId);
        Assert.Equal("Reader One", overdueLoan.ReaderName);
        Assert.Equal(3, overdueLoan.CopyId);
        Assert.Equal("CP-003", overdueLoan.CopyCode);
        Assert.Equal(2, overdueLoan.BookId);
        Assert.Equal("Design Patterns", overdueLoan.BookTitle);
        Assert.Equal(DateTimeKind.Utc, overdueLoan.LoanDate.Kind);
        Assert.Equal(DateTimeKind.Utc, overdueLoan.DueDate.Kind);
        Assert.Null(overdueLoan.ReturnDate);
        Assert.Equal("Overdue", overdueLoan.Status);

        // 3. returned
        var returned = await service.GetDrillDownAsync("returned", null, dates.FromDate, dates.ToDate, null);
        Assert.Equal(2, returned.Count);
        Assert.All(returned, l =>
        {
            Assert.Equal("Returned", l.Status);
            Assert.NotNull(l.ReturnDate);
        });

        // 4. category
        var byCategory = await service.GetDrillDownAsync("category", "2", dates.FromDate, dates.ToDate, null);
        var cat2Loan = Assert.Single(byCategory);
        Assert.Equal(4, cat2Loan.Id);

        // 5. month (partial intersection with fromDate excludes Loan 3 on day 2 when fromDate is day 4!)
        var prevMonthValue = $"{dates.PrevMonthStart:yyyy-MM}";
        var partialMonthFrom = dates.PrevMonthStart.AddDays(3).ToString("yyyy-MM-dd");
        var intersectedMonth = await service.GetDrillDownAsync("month", prevMonthValue, partialMonthFrom, dates.ToDate, null);
        Assert.Equal(2, intersectedMonth.Count);
        Assert.DoesNotContain(intersectedMonth, l => l.Id == 3);

        var nonIntersectingMonth = dates.PrevMonthStart.AddMonths(-5).ToString("yyyy-MM");
        var emptyMonth = await service.GetDrillDownAsync("month", nonIntersectingMonth, dates.FromDate, dates.ToDate, null);
        Assert.Empty(emptyMonth);

        // 6. book
        var byBook = await service.GetDrillDownAsync("book", "1", dates.FromDate, dates.ToDate, null);
        Assert.Equal(2, byBook.Count);
        Assert.All(byBook, l => Assert.Equal(1, l.BookId));

        // CamelCase JSON keys match TV3 LoanDto
        var json = JsonSerializer.Serialize(
            overdueLoan,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        using var doc = JsonDocument.Parse(json);
        foreach (var prop in new[]
        {
            "id", "readerId", "readerName", "copyId", "copyCode", "bookId",
            "bookTitle", "loanDate", "dueDate", "returnDate", "status", "renewalCount"
        })
        {
            Assert.True(doc.RootElement.TryGetProperty(prop, out _), $"Missing camelCase property '{prop}'.");
        }
    }

    [Fact]
    public async Task ExportReportAsync_Csv_NeutralizesAllFormulaTriggersAndOmitsUtf8Bom()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        await SeedFormulaInjectionScenarioAsync(db);
        var service = new ReportService(db);

        var file = await service.ExportReportAsync("csv", null, null, null);

        Assert.StartsWith("text/csv", file.ContentType);
        TestHelpers.AssertNoUtf8Bom(file.Content);

        var csv = Encoding.UTF8.GetString(file.Content);
        Assert.Contains("'=cmd|' /C calc'!A0", csv);
        Assert.Contains("\"'  =HYPERLINK(\"\"http://evil\"\", \"\"x\"\")\"", csv);
        Assert.Contains("\"'+1+1, \"\"Quoted\"\" Title\"", csv);
        Assert.Contains("'-2+3", csv);
        Assert.Contains("'@SUM(1,2)", csv);
        Assert.Contains("'\t=1+2", csv);
        Assert.Contains("'\r=1+3", csv);
    }

    [Fact]
    public async Task ExportReportAsync_JsonAndXml_ProduceValidPayloadsWithoutBom()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var dates = await SeedComprehensiveScenarioAsync(db);
        var service = new ReportService(db);

        var jsonFile = await service.ExportReportAsync("json", dates.FromDate, dates.ToDate, null);
        TestHelpers.AssertNoUtf8Bom(jsonFile.Content);
        using var doc = JsonDocument.Parse(jsonFile.Content);
        var kpis = doc.RootElement.GetProperty("kpis");
        Assert.Equal(2, kpis.GetProperty("activeLoans").GetInt32());
        Assert.Equal(1, kpis.GetProperty("overdueLoans").GetInt32());
        Assert.Equal(6, kpis.GetProperty("activeInventoryCopies").GetInt32());

        var xmlFile = await service.ExportReportAsync("xml", dates.FromDate, dates.ToDate, null);
        TestHelpers.AssertNoUtf8Bom(xmlFile.Content);
        using var ms = new MemoryStream(xmlFile.Content);
        var xDoc = XDocument.Load(ms);
        Assert.Equal("LibraryReport", xDoc.Root?.Name.LocalName);
        Assert.Equal("2", xDoc.Root?.Element("Kpis")?.Element("ActiveLoans")?.Value);
        Assert.Equal("6", xDoc.Root?.Element("Kpis")?.Element("ActiveInventoryCopies")?.Value);
    }

    [Fact]
    public async Task DrillDownAndExport_EnforceMaxRowsBounds()
    {
        await using var db = TestHelpers.CreateInMemoryDbContext();
        var dates = await SeedComprehensiveScenarioAsync(db);
        var service = new ReportService(db);

        var limited = await service.GetDrillDownAsync("active", null, dates.FromDate, dates.ToDate, null, maxRows: 1);
        Assert.Single(limited);

        var drillLow = await Assert.ThrowsAsync<ApiException>(() =>
            service.GetDrillDownAsync("active", null, dates.FromDate, dates.ToDate, null, maxRows: 0));
        Assert.Equal(HttpStatusCode.BadRequest, drillLow.StatusCode);
        Assert.Equal("INVALID_MAX_ROWS", drillLow.Code);

        var drillHigh = await Assert.ThrowsAsync<ApiException>(() =>
            service.GetDrillDownAsync("active", null, dates.FromDate, dates.ToDate, null, maxRows: ReportService.MaxReportRows + 1));
        Assert.Equal(HttpStatusCode.BadRequest, drillHigh.StatusCode);
        Assert.Equal("INVALID_MAX_ROWS", drillHigh.Code);

        var exportLow = await Assert.ThrowsAsync<ApiException>(() =>
            service.ExportReportAsync("csv", dates.FromDate, dates.ToDate, null, maxRows: 0));
        Assert.Equal(HttpStatusCode.BadRequest, exportLow.StatusCode);
        Assert.Equal("INVALID_MAX_ROWS", exportLow.Code);

        var exportHigh = await Assert.ThrowsAsync<ApiException>(() =>
            service.ExportReportAsync("csv", dates.FromDate, dates.ToDate, null, maxRows: ReportService.MaxReportRows + 1));
        Assert.Equal(HttpStatusCode.BadRequest, exportHigh.StatusCode);
        Assert.Equal("INVALID_MAX_ROWS", exportHigh.Code);
    }
}
