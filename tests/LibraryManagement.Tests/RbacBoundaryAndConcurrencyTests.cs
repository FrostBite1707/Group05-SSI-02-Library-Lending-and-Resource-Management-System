using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagement.Tests;

public class RbacBoundaryAndConcurrencyTests : IClassFixture<LibraryApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly LibraryApiFactory _factory;

    public RbacBoundaryAndConcurrencyTests(LibraryApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(long UserId, long? ReaderId, string Token)> CreateLoggedInUserAsync(
        HttpClient client,
        RoleName roleName,
        bool linkReader = false,
        int? customMaxActiveLoans = null)
    {
        using var scope = _factory.Services.CreateScope();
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
            FullName = $"Test {roleName} {unique}",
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
            MembershipType membershipType;
            if (customMaxActiveLoans.HasValue)
            {
                membershipType = new MembershipType
                {
                    Name = $"ConcTier_{unique}",
                    MaxActiveLoans = (short)customMaxActiveLoans.Value,
                    LoanDays = 14,
                    MaxRenewals = 2,
                    RenewalDays = 7,
                    FinePerDay = 5000m,
                    BlockThreshold = 50000m,
                    MaxReservations = 3,
                    AnnualFee = 0m
                };
                db.MembershipTypes.Add(membershipType);
                await db.SaveChangesAsync();
            }
            else
            {
                membershipType = await db.MembershipTypes.FirstAsync(m => m.Name == "Standard");
            }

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

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            db.Memberships.Add(new Membership
            {
                ReaderId = reader.ReaderId,
                MembershipTypeId = membershipType.MembershipTypeId,
                StartDate = today.AddDays(-1),
                EndDate = today.AddYears(1),
                Status = MembershipStatus.ACTIVE
            });
            await db.SaveChangesAsync();
            readerId = reader.ReaderId;
        }

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = username,
            Password = password
        });
        loginResp.EnsureSuccessStatusCode();
        var payload = await loginResp.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        return (user.UserId, readerId, payload!.AccessToken);
    }

    private async Task<(Book Book, List<Copy> Copies, long CategoryId, long PublisherId, long AuthorId)> SeedBookWithCopiesAsync(
        int copyCount,
        long createdByUserId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var unique = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var category = new Category { Name = $"Cat-{unique}" };
        var publisher = new Publisher { Name = $"Pub-{unique}" };
        var author = new Author { FullName = $"Author {unique}" };
        db.Categories.Add(category);
        db.Publishers.Add(publisher);
        db.Authors.Add(author);
        await db.SaveChangesAsync();

        var isbn12 = $"978{Math.Abs(Guid.NewGuid().GetHashCode()):D9}"[..12];
        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            var digit = isbn12[i] - '0';
            sum += (i % 2 == 0) ? digit : digit * 3;
        }
        var checkDigit = (10 - (sum % 10)) % 10;

        var book = new Book
        {
            Isbn = $"{isbn12}{checkDigit}",
            Title = $"Book {unique}",
            PublicationYear = 2024,
            CategoryId = category.CategoryId,
            PublisherId = publisher.PublisherId,
            CreatedBy = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };
        db.Books.Add(book);
        await db.SaveChangesAsync();

        db.BookAuthors.Add(new BookAuthor { BookId = book.BookId, AuthorId = author.AuthorId, AuthorOrder = 1 });

        var copies = new List<Copy>();
        for (var i = 1; i <= copyCount; i++)
        {
            var copy = new Copy
            {
                BookId = book.BookId,
                CopyCode = $"CP-{unique}-{i:D2}",
                Status = CopyStatus.AVAILABLE,
                UpdatedAt = DateTime.UtcNow
            };
            copies.Add(copy);
            db.Copies.Add(copy);
        }

        await db.SaveChangesAsync();
        return (book, copies, category.CategoryId, publisher.PublisherId, author.AuthorId);
    }

    private static HttpRequestMessage AuthorizedRequest(HttpMethod method, string url, string token, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }
        return req;
    }

    [Fact]
    public async Task RbacAndOwnership_ReaderCannotAccessOtherReadersResources_AndRoleMatrixEnforced()
    {
        using var client = _factory.CreateClient();
        var (libId, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, _, mgrToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARY_MANAGER);
        var (_, r1Id, r1Token) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);
        var (_, r2Id, r2Token) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);

        var (book, copies, _, _, _) = await SeedBookWithCopiesAsync(1, libId);

        // Create loan for R1
        long r1LoanId;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = r1Id, copyCode = copies[0].CopyCode }))
            r1LoanId = (await (await client.SendAsync(req)).Content.ReadFromJsonAsync<LoanResponse>(JsonOptions))!.LoanId;

        // Create reservation for R2
        long r2ResId;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/reservations", r2Token, new { bookId = book.BookId }))
            r2ResId = (await (await client.SendAsync(req)).Content.ReadFromJsonAsync<ReservationResponse>(JsonOptions))!.ReservationId;

        // Seed penalty for R1
        long r1PenaltyId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var pen = new Penalty
            {
                LoanId = r1LoanId,
                ReaderId = r1Id!.Value,
                PenaltyType = PenaltyType.OVERDUE,
                DaysOverdue = 2,
                RateApplied = 5000m,
                Amount = 10000m,
                AmountPaid = 0m,
                Status = PenaltyStatus.UNPAID,
                CalculatedAt = DateTime.UtcNow
            };
            db.Penalties.Add(pen);
            await db.SaveChangesAsync();
            r1PenaltyId = pen.PenaltyId;
        }

        // Ownership: R2 cannot access R1's profile, loan, history, renew, or penalty -> 403
        using (var req = AuthorizedRequest(HttpMethod.Get, $"/api/readers/{r1Id}", r2Token))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);
        using (var req = AuthorizedRequest(HttpMethod.Get, $"/api/loans/{r1LoanId}", r2Token))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);
        using (var req = AuthorizedRequest(HttpMethod.Get, $"/api/loans/{r1LoanId}/history", r2Token))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);
        using (var req = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{r1LoanId}/renew", r2Token))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);
        using (var req = AuthorizedRequest(HttpMethod.Get, $"/api/penalties/{r1PenaltyId}", r2Token))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);

        // Ownership: R1 cannot cancel R2's reservation -> 403
        using (var req = AuthorizedRequest(HttpMethod.Delete, $"/api/reservations/{r2ResId}", r1Token))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);

        // Role matrix: LIBRARY_MANAGER gets 403 on renew, reservation, create loan, pay penalty
        using (var req = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{r1LoanId}/renew", mgrToken))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/reservations", mgrToken, new { bookId = book.BookId, readerId = r1Id }))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", mgrToken, new { readerId = r1Id, copyCode = copies[0].CopyCode }))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);
        using (var req = AuthorizedRequest(HttpMethod.Post, $"/api/penalties/{r1PenaltyId}/pay", mgrToken, new { paidAmount = 10000m, method = "CASH" }))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);

        // Role matrix: LIBRARIAN gets 403 on waive penalty and /api/users
        using (var req = AuthorizedRequest(HttpMethod.Post, $"/api/penalties/{r1PenaltyId}/waive", libToken, new { reason = "Unauthorized waive" }))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);
        using (var req = AuthorizedRequest(HttpMethod.Get, "/api/users", libToken))
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(req)).StatusCode);
    }

    [Fact]
    public async Task BoundaryValidation_InvalidIsbnWeakPasswordWaiveReasonAndInvertedReportDatesReturn400()
    {
        using var client = _factory.CreateClient();
        var (libId, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, _, mgrToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARY_MANAGER);
        var (_, rId, _) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);
        var (_, copies, catId, pubId, authorId) = await SeedBookWithCopiesAsync(1, libId);

        // Invalid short ISBN -> 400
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/books", libToken, new
        {
            isbn = "1234",
            title = "Bad ISBN",
            publicationYear = 2024,
            categoryId = catId,
            publisherId = pubId,
            authorIds = new[] { authorId }
        }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(req)).StatusCode);
        }

        // Invalid ISBN-13 checksum -> 400
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/books", libToken, new
        {
            isbn = "978-0132350889",
            title = "Bad Checksum",
            publicationYear = 2024,
            categoryId = catId,
            publisherId = pubId,
            authorIds = new[] { authorId }
        }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(req)).StatusCode);
        }

        // Weak password on register -> 400
        var weakReg = await client.PostAsJsonAsync("/api/auth/register", new
        {
            username = $"weak_{Guid.NewGuid():N}"[..14],
            password = "weak",
            fullName = "Weak Password User",
            email = $"weak_{Guid.NewGuid():N}@example.com"
        });
        Assert.Equal(HttpStatusCode.BadRequest, weakReg.StatusCode);

        // Inverted report date range -> 400
        using (var req = AuthorizedRequest(HttpMethod.Get, "/api/reports/dashboard?fromDate=2026-12-31&toDate=2026-01-01", mgrToken))
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(req)).StatusCode);

        // Waive reason length boundaries: empty ("") -> 400, 256 chars -> 400, 255 chars -> 200
        long penId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var loan = new Loan
            {
                ReaderId = rId!.Value,
                CopyId = copies[0].CopyId,
                IssuedBy = libId,
                LoanDate = DateTime.UtcNow.AddDays(-10),
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)),
                Status = LoanStatus.RETURNED
            };
            db.Loans.Add(loan);
            await db.SaveChangesAsync();

            var pen = new Penalty
            {
                LoanId = loan.LoanId,
                ReaderId = rId.Value,
                PenaltyType = PenaltyType.OVERDUE,
                DaysOverdue = 2,
                RateApplied = 5000m,
                Amount = 10000m,
                AmountPaid = 0m,
                Status = PenaltyStatus.UNPAID,
                CalculatedAt = DateTime.UtcNow
            };
            db.Penalties.Add(pen);
            await db.SaveChangesAsync();
            penId = pen.PenaltyId;
        }

        using (var req = AuthorizedRequest(HttpMethod.Post, $"/api/penalties/{penId}/waive", mgrToken, new { reason = "" }))
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(req)).StatusCode);

        using (var req = AuthorizedRequest(HttpMethod.Post, $"/api/penalties/{penId}/waive", mgrToken, new { reason = new string('A', 256) }))
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(req)).StatusCode);

        using (var req = AuthorizedRequest(HttpMethod.Post, $"/api/penalties/{penId}/waive", mgrToken, new { reason = new string('A', 255) }))
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(req)).StatusCode);
    }

    [Fact]
    public async Task Concurrency_ParallelBorrowSameCopy_OnlyOneSucceeds_AndCopyStatusRemainsConsistent()
    {
        using var client = _factory.CreateClient();
        var (libId, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, r1Id, _) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);
        var (_, r2Id, _) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);
        var (_, copies, _, _, _) = await SeedBookWithCopiesAsync(1, libId);

        using var c1 = _factory.CreateClient();
        using var c2 = _factory.CreateClient();

        var t1 = Task.Run(async () =>
        {
            using var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = r1Id, copyCode = copies[0].CopyCode });
            return await c1.SendAsync(req);
        });
        var t2 = Task.Run(async () =>
        {
            using var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = r2Id, copyCode = copies[0].CopyCode });
            return await c2.SendAsync(req);
        });

        var responses = await Task.WhenAll(t1, t2);
        var statuses = responses.Select(r => r.StatusCode).ToList();

        Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Created));
        Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Conflict));

        // Verify DB invariant: exactly 1 active loan and copy is ON_LOAN
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var activeLoans = await db.Loans.CountAsync(l => l.CopyId == copies[0].CopyId && l.Status == LoanStatus.ACTIVE);
            var copy = await db.Copies.FirstAsync(c => c.CopyId == copies[0].CopyId);
            Assert.Equal(1, activeLoans);
            Assert.Equal(CopyStatus.ON_LOAN, copy.Status);
        }

        // State invariant: manual copy status override while ON_LOAN -> 409 Conflict
        using (var statusReq = AuthorizedRequest(HttpMethod.Put, $"/api/copies/{copies[0].CopyId}/status", libToken, new { status = "AVAILABLE" }))
        {
            Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(statusReq)).StatusCode);
        }
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var copy = await db.Copies.FirstAsync(c => c.CopyId == copies[0].CopyId);
            Assert.Equal(CopyStatus.ON_LOAN, copy.Status);
        }
    }

    [Fact]
    public async Task Concurrency_ParallelBorrowAtRemainingQuotaOne_NeverExceedsMaxActiveLoans()
    {
        using var client = _factory.CreateClient();
        var (libId, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, rId, _) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true, customMaxActiveLoans: 1);
        var (_, copies, _, _, _) = await SeedBookWithCopiesAsync(2, libId);

        using var c1 = _factory.CreateClient();
        using var c2 = _factory.CreateClient();

        var t1 = Task.Run(async () =>
        {
            using var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = rId, copyCode = copies[0].CopyCode });
            return await c1.SendAsync(req);
        });
        var t2 = Task.Run(async () =>
        {
            using var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = rId, copyCode = copies[1].CopyCode });
            return await c2.SendAsync(req);
        });

        var responses = await Task.WhenAll(t1, t2);
        var statuses = responses.Select(r => r.StatusCode).ToList();

        Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Created));
        Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Conflict));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var activeCount = await db.Loans.CountAsync(l => l.ReaderId == rId!.Value && l.Status == LoanStatus.ACTIVE);
        Assert.Equal(1, activeCount);
    }

    [Fact]
    public async Task Concurrency_ParallelDoublePaySamePenalty_OnlyOnePaymentSucceeds()
    {
        using var client = _factory.CreateClient();
        var (libId, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, rId, _) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);
        var (_, copies, _, _, _) = await SeedBookWithCopiesAsync(1, libId);

        long penaltyId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var loan = new Loan
            {
                ReaderId = rId!.Value,
                CopyId = copies[0].CopyId,
                IssuedBy = libId,
                LoanDate = DateTime.UtcNow.AddDays(-14),
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-4)),
                Status = LoanStatus.RETURNED
            };
            db.Loans.Add(loan);
            await db.SaveChangesAsync();

            var pen = new Penalty
            {
                LoanId = loan.LoanId,
                ReaderId = rId.Value,
                PenaltyType = PenaltyType.OVERDUE,
                DaysOverdue = 4,
                RateApplied = 5000m,
                Amount = 20000m,
                AmountPaid = 0m,
                Status = PenaltyStatus.UNPAID,
                CalculatedAt = DateTime.UtcNow
            };
            db.Penalties.Add(pen);
            await db.SaveChangesAsync();
            penaltyId = pen.PenaltyId;
        }

        using var c1 = _factory.CreateClient();
        using var c2 = _factory.CreateClient();

        var t1 = Task.Run(async () =>
        {
            using var req = AuthorizedRequest(HttpMethod.Post, $"/api/penalties/{penaltyId}/pay", libToken, new { paidAmount = 20000m, method = "CASH" });
            return await c1.SendAsync(req);
        });
        var t2 = Task.Run(async () =>
        {
            using var req = AuthorizedRequest(HttpMethod.Post, $"/api/penalties/{penaltyId}/pay", libToken, new { paidAmount = 20000m, method = "CASH" });
            return await c2.SendAsync(req);
        });

        var responses = await Task.WhenAll(t1, t2);
        var statuses = responses.Select(r => r.StatusCode).ToList();

        Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Created));
        Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Conflict));

        using var scope2 = _factory.Services.CreateScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var paymentCount = await db2.Payments.CountAsync(p => p.PenaltyId == penaltyId);
        var updatedPenalty = await db2.Penalties.FirstAsync(p => p.PenaltyId == penaltyId);
        Assert.Equal(1, paymentCount);
        Assert.Equal(PenaltyStatus.PAID, updatedPenalty.Status);
    }
}
