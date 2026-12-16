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

public class CirculationAndBusinessRulesTests : IClassFixture<LibraryApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly LibraryApiFactory _factory;

    public CirculationAndBusinessRulesTests(LibraryApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(long UserId, long? ReaderId, string Username, string Password, string Token)> CreateLoggedInUserAsync(
        HttpClient client,
        RoleName roleName,
        bool linkReader = false,
        int? customMaxActiveLoans = null,
        int? customMaxRenewals = null,
        decimal? customBlockThreshold = null)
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
            if (customMaxActiveLoans.HasValue || customMaxRenewals.HasValue || customBlockThreshold.HasValue)
            {
                membershipType = new MembershipType
                {
                    Name = $"TestTier_{unique}",
                    MaxActiveLoans = (short)(customMaxActiveLoans ?? 5),
                    LoanDays = 14,
                    MaxRenewals = (short)(customMaxRenewals ?? 2),
                    RenewalDays = 7,
                    FinePerDay = 5000m,
                    BlockThreshold = customBlockThreshold ?? 50000m,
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
        Assert.NotNull(payload);
        return (user.UserId, readerId, username, password, payload.AccessToken);
    }

    private async Task<(Book Book, List<Copy> Copies)> SeedBookWithCopiesAsync(int copyCount, long createdByUserId)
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
        var validIsbn13 = $"{isbn12}{checkDigit}";

        var book = new Book
        {
            Isbn = validIsbn13,
            Title = $"Test Book {unique}",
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
        return (book, copies);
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
    public async Task Register_AutoCreatesActiveStandardMembership_AndReaderCanBorrowImmediately()
    {
        using var client = _factory.CreateClient();
        var unique = Guid.NewGuid().ToString("N")[..8];

        var regResp = await client.PostAsJsonAsync("/api/auth/register", new RegisterAccountRequest
        {
            Username = $"reg_{unique}",
            Password = "Password123!",
            FullName = $"Registered Reader {unique}",
            Email = $"reg_{unique}@example.com",
            Phone = "0901234567"
        });

        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var login = await regResp.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(login);
        Assert.Equal("READER", login.User.RoleName);
        Assert.NotNull(login.User.ReaderId);

        // Verify Standard Membership exists in DB
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var membership = await db.Memberships
                .Include(m => m.MembershipType)
                .FirstOrDefaultAsync(m => m.ReaderId == login.User.ReaderId.Value);
            Assert.NotNull(membership);
            Assert.Equal(MembershipStatus.ACTIVE, membership.Status);
            Assert.Equal("Standard", membership.MembershipType.Name);
        }

        // Librarian can immediately issue a loan to the newly registered reader
        var (libUserId, _, _, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, copies) = await SeedBookWithCopiesAsync(1, libUserId);

        using var borrowReq = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new
        {
            readerId = login.User.ReaderId.Value,
            copyId = copies[0].CopyId
        });
        var borrowResp = await client.SendAsync(borrowReq);
        Assert.Equal(HttpStatusCode.Created, borrowResp.StatusCode);
    }

    [Fact]
    public async Task AdminUserEndpoints_UpdateRoleAndStatus_AndBlockSelfDemotionOrLockout()
    {
        using var client = _factory.CreateClient();
        var (adminId, _, _, _, adminToken) = await CreateLoggedInUserAsync(client, RoleName.ADMINISTRATOR);
        var (targetId, _, _, _, _) = await CreateLoggedInUserAsync(client, RoleName.READER);

        // Update another user's role -> 200
        using (var roleReq = AuthorizedRequest(HttpMethod.Put, $"/api/users/{targetId}/role", adminToken, new { roleName = "LIBRARIAN" }))
        {
            var resp = await client.SendAsync(roleReq);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var updated = await resp.Content.ReadFromJsonAsync<UserResponse>(JsonOptions);
            Assert.Equal("LIBRARIAN", updated!.RoleName);
        }

        // Update another user's status -> 200
        using (var statusReq = AuthorizedRequest(HttpMethod.Put, $"/api/users/{targetId}/status", adminToken, new { isActive = false }))
        {
            var resp = await client.SendAsync(statusReq);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var updated = await resp.Content.ReadFromJsonAsync<UserResponse>(JsonOptions);
            Assert.False(updated!.IsActive);
        }

        // Self-demotion -> 409 Conflict
        using (var selfRoleReq = AuthorizedRequest(HttpMethod.Put, $"/api/users/{adminId}/role", adminToken, new { role = "Librarian" }))
        {
            var resp = await client.SendAsync(selfRoleReq);
            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        }

        // Self-deactivation -> 409 Conflict
        using (var selfStatusReq = AuthorizedRequest(HttpMethod.Put, $"/api/users/{adminId}/status", adminToken, new { isActive = false }))
        {
            var resp = await client.SendAsync(selfStatusReq);
            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        }
    }

    [Fact]
    public async Task CreateLoan_EnforcesExactBorrowLimit_AndBlocksUnpaidPenaltiesAtThreshold()
    {
        using var client = _factory.CreateClient();
        var (libId, _, _, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, readerId, _, _, _) = await CreateLoggedInUserAsync(
            client,
            RoleName.READER,
            linkReader: true,
            customMaxActiveLoans: 2,
            customBlockThreshold: 10000m);

        var (_, copies) = await SeedBookWithCopiesAsync(3, libId);

        // 1st loan -> 201
        using (var r1 = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId, copyCode = copies[0].CopyCode }))
            Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(r1)).StatusCode);

        // 2nd loan (exact limit = 2) -> 201
        using (var r2 = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId, copyId = copies[1].CopyId }))
            Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(r2)).StatusCode);

        // 3rd loan (limit + 1) -> 409 Conflict
        using (var r3 = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId, copyCode = copies[2].CopyCode }))
        {
            var resp = await client.SendAsync(r3);
            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.Equal("BORROW_LIMIT_EXCEEDED", doc.RootElement.GetProperty("code").GetString());
        }

        // Now test unpaid penalty block on a fresh reader with threshold 10000
        var (_, blockedReaderId, _, _, _) = await CreateLoggedInUserAsync(
            client,
            RoleName.READER,
            linkReader: true,
            customMaxActiveLoans: 5,
            customBlockThreshold: 10000m);

        // Seed an unpaid penalty >= threshold
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var dummyLoan = new Loan
            {
                ReaderId = blockedReaderId!.Value,
                CopyId = copies[0].CopyId,
                IssuedBy = libId,
                LoanDate = DateTime.UtcNow.AddDays(-20),
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-6)),
                Status = LoanStatus.RETURNED
            };
            db.Loans.Add(dummyLoan);
            await db.SaveChangesAsync();

            db.Penalties.Add(new Penalty
            {
                LoanId = dummyLoan.LoanId,
                ReaderId = blockedReaderId.Value,
                PenaltyType = PenaltyType.OVERDUE,
                DaysOverdue = 3,
                RateApplied = 5000m,
                Amount = 15000m,
                AmountPaid = 0m,
                Status = PenaltyStatus.UNPAID,
                CalculatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        using (var blockedReq = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = blockedReaderId, copyCode = copies[2].CopyCode }))
        {
            var resp = await client.SendAsync(blockedReq);
            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.Equal("UNPAID_PENALTIES_BLOCKED", doc.RootElement.GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task RenewLoan_EnforcesMaxLimit_OverdueBlock_AndReservationBlock_WithStatusHistory()
    {
        using var client = _factory.CreateClient();
        var (libId, _, _, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, reader1Id, _, _, reader1Token) = await CreateLoggedInUserAsync(
            client, RoleName.READER, linkReader: true, customMaxRenewals: 1);
        var (_, reader2Id, _, _, reader2Token) = await CreateLoggedInUserAsync(
            client, RoleName.READER, linkReader: true);

        var (book1, copies1) = await SeedBookWithCopiesAsync(1, libId);

        // Borrow book1
        long loan1Id;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = reader1Id, copyCode = copies1[0].CopyCode }))
        {
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            var loan = await resp.Content.ReadFromJsonAsync<LoanResponse>(JsonOptions);
            loan1Id = loan!.LoanId;
            Assert.NotEmpty(loan.StatusHistory);
            Assert.Equal("ACTIVE", loan.StatusHistory[0].ToStatus);
        }

        // 1st renewal (up to MaxRenewals = 1) succeeds
        using (var renew1 = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{loan1Id}/renew", reader1Token))
        {
            var resp = await client.SendAsync(renew1);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var renewal = await resp.Content.ReadFromJsonAsync<RenewalResponse>(JsonOptions);
            Assert.Equal(1, renewal!.RenewalNumber);
            Assert.Equal(0, renewal.RenewalsRemaining);
        }

        // 2nd renewal (MaxRenewals + 1) -> 409 Conflict
        using (var renew2 = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{loan1Id}/renew", reader1Token))
        {
            var resp = await client.SendAsync(renew2);
            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        }

        // Check LoanStatusHistory has ACTIVE and RENEWED entries
        using (var histReq = AuthorizedRequest(HttpMethod.Get, $"/api/loans/{loan1Id}/history", reader1Token))
        {
            var resp = await client.SendAsync(histReq);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var history = await resp.Content.ReadFromJsonAsync<List<LoanStatusHistoryItem>>(JsonOptions);
            Assert.NotNull(history);
            Assert.Contains(history, h => h.ToStatus == "ACTIVE");
            Assert.Contains(history, h => h.ToStatus == "RENEWED");
        }

        // Overdue renewal block
        var (_, copies2) = await SeedBookWithCopiesAsync(1, libId);
        long overdueLoanId;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = reader2Id, copyCode = copies2[0].CopyCode }))
        {
            var resp = await client.SendAsync(req);
            var loan = await resp.Content.ReadFromJsonAsync<LoanResponse>(JsonOptions);
            overdueLoanId = loan!.LoanId;
        }
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var l = await db.Loans.FirstAsync(x => x.LoanId == overdueLoanId);
            l.DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2));
            await db.SaveChangesAsync();
        }
        using (var overdueRenew = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{overdueLoanId}/renew", reader2Token))
        {
            var resp = await client.SendAsync(overdueRenew);
            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.Equal("RENEWAL_BLOCKED_OVERDUE", doc.RootElement.GetProperty("code").GetString());
        }

        // Reservation block on renewal
        var (book3, copies3) = await SeedBookWithCopiesAsync(1, libId);
        long reservedLoanId;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = reader2Id, copyCode = copies3[0].CopyCode }))
        {
            var resp = await client.SendAsync(req);
            var loan = await resp.Content.ReadFromJsonAsync<LoanResponse>(JsonOptions);
            reservedLoanId = loan!.LoanId;
        }
        using (var resReq = AuthorizedRequest(HttpMethod.Post, "/api/reservations", reader1Token, new { bookId = book3.BookId }))
        {
            Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(resReq)).StatusCode);
        }
        using (var blockedRenew = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{reservedLoanId}/renew", reader2Token))
        {
            Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(blockedRenew)).StatusCode);
        }
    }

    [Fact]
    public async Task ReservationFifoLifecycle_ReturnHoldsForFirst_CancelPromotesNextThenFreesCopy()
    {
        using var client = _factory.CreateClient();
        var (libId, _, _, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, r1Id, _, _, _) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);
        var (_, r2Id, _, _, r2Token) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);
        var (_, r3Id, _, _, r3Token) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);

        var (book, copies) = await SeedBookWithCopiesAsync(1, libId);

        // R1 borrows the only copy
        long loanId;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = r1Id, copyCode = copies[0].CopyCode }))
        {
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            loanId = (await resp.Content.ReadFromJsonAsync<LoanResponse>(JsonOptions))!.LoanId;
        }

        // R2 reserves (pos 1), then R3 reserves (pos 2)
        long res2Id, res3Id;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/reservations", r2Token, new { bookId = book.BookId }))
        {
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            var res = await resp.Content.ReadFromJsonAsync<ReservationResponse>(JsonOptions);
            res2Id = res!.ReservationId;
            Assert.Equal(1, res.QueuePosition);
            Assert.Equal(ReservationStatus.PENDING, res.Status);
        }
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/reservations", r3Token, new { bookId = book.BookId }))
        {
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            var res = await resp.Content.ReadFromJsonAsync<ReservationResponse>(JsonOptions);
            res3Id = res!.ReservationId;
            Assert.Equal(2, res.QueuePosition);
        }

        // R1 returns copy -> Copy becomes ON_HOLD for R2 (READY)
        using (var retReq = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{loanId}/return", libToken, new { conditionOnReturn = "GOOD" }))
        {
            var resp = await client.SendAsync(retReq);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var ret = await resp.Content.ReadFromJsonAsync<ReturnResponse>(JsonOptions);
            Assert.Equal("ON_HOLD", ret!.CopyStatus);
            Assert.NotNull(ret.ReservationTriggered);
            Assert.Equal(res2Id, ret.ReservationTriggered!.ReservationId);
        }

        // R3 cannot borrow the held copy -> 409 Conflict
        using (var stealReq = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId = r3Id, copyCode = copies[0].CopyCode }))
        {
            Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(stealReq)).StatusCode);
        }

        // R2 cancels READY reservation -> R3 promoted to READY, copy stays ON_HOLD
        using (var cancel2 = AuthorizedRequest(HttpMethod.Delete, $"/api/reservations/{res2Id}", r2Token))
        {
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(cancel2)).StatusCode);
        }
        using (var get3 = AuthorizedRequest(HttpMethod.Get, $"/api/reservations/{res3Id}", r3Token))
        {
            var res3 = await (await client.SendAsync(get3)).Content.ReadFromJsonAsync<ReservationResponse>(JsonOptions);
            Assert.Equal(ReservationStatus.READY, res3!.Status);
            Assert.Equal(copies[0].CopyId, res3.ReservedCopyId);
        }

        // R3 cancels READY reservation (no remaining pending) -> Copy returns to AVAILABLE
        using (var cancel3 = AuthorizedRequest(HttpMethod.Delete, $"/api/reservations/{res3Id}", r3Token))
        {
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(cancel3)).StatusCode);
        }
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var copy = await db.Copies.FirstAsync(c => c.CopyId == copies[0].CopyId);
            Assert.Equal(CopyStatus.AVAILABLE, copy.Status);
        }
    }

    [Fact]
    public async Task OverdueReturn_CreatesPenaltyAndHistory_ExactDueDateCreatesNoPenalty_PayAndWaiveWork()
    {
        using var client = _factory.CreateClient();
        var (libId, _, _, _, libToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARIAN);
        var (_, _, _, _, mgrToken) = await CreateLoggedInUserAsync(client, RoleName.LIBRARY_MANAGER);
        var (_, readerId, _, _, _) = await CreateLoggedInUserAsync(client, RoleName.READER, linkReader: true);

        var (_, copies) = await SeedBookWithCopiesAsync(3, libId);

        // 1) Boundary: Return on exact DueDate (0 days late) -> no penalty
        long onTimeLoanId;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId, copyCode = copies[0].CopyCode }))
            onTimeLoanId = (await (await client.SendAsync(req)).Content.ReadFromJsonAsync<LoanResponse>(JsonOptions))!.LoanId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var l = await db.Loans.FirstAsync(x => x.LoanId == onTimeLoanId);
            l.DueDate = DateOnly.FromDateTime(DateTime.UtcNow);
            await db.SaveChangesAsync();
        }
        using (var retReq = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{onTimeLoanId}/return", libToken, new { conditionOnReturn = "GOOD" }))
        {
            var ret = await (await client.SendAsync(retReq)).Content.ReadFromJsonAsync<ReturnResponse>(JsonOptions);
            Assert.Equal(0, ret!.DaysOverdue);
            Assert.Null(ret.PenaltyId);
            Assert.Equal(0m, ret.PenaltyAmount);
        }

        // 2) Overdue return (3 days late) -> Penalty created, LoanStatusHistory has ACTIVE -> OVERDUE -> RETURNED, then PAID
        long lateLoan1Id;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId, copyCode = copies[1].CopyCode }))
            lateLoan1Id = (await (await client.SendAsync(req)).Content.ReadFromJsonAsync<LoanResponse>(JsonOptions))!.LoanId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var l = await db.Loans.FirstAsync(x => x.LoanId == lateLoan1Id);
            l.DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3));
            await db.SaveChangesAsync();
        }

        long penalty1Id;
        decimal penalty1Amount;
        using (var retReq = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{lateLoan1Id}/return", libToken, new { conditionOnReturn = "GOOD" }))
        {
            var ret = await (await client.SendAsync(retReq)).Content.ReadFromJsonAsync<ReturnResponse>(JsonOptions);
            Assert.Equal(3, ret!.DaysOverdue);
            Assert.NotNull(ret.PenaltyId);
            Assert.True(ret.PenaltyAmount > 0m);
            penalty1Id = ret.PenaltyId!.Value;
            penalty1Amount = ret.PenaltyAmount;
        }

        // Check LoanStatusHistory on returned overdue loan
        using (var detailReq = AuthorizedRequest(HttpMethod.Get, $"/api/loans/{lateLoan1Id}", libToken))
        {
            var loanDetail = await (await client.SendAsync(detailReq)).Content.ReadFromJsonAsync<LoanResponse>(JsonOptions);
            Assert.Contains(loanDetail!.StatusHistory, h => h.ToStatus == "ACTIVE");
            Assert.Contains(loanDetail.StatusHistory, h => h.ToStatus == "OVERDUE");
            Assert.Contains(loanDetail.StatusHistory, h => h.ToStatus == "RETURNED");
        }

        // Pay penalty via /pay alias
        using (var payReq = AuthorizedRequest(HttpMethod.Post, $"/api/penalties/{penalty1Id}/pay", libToken, new { paidAmount = penalty1Amount, method = "CASH" }))
        {
            var resp = await client.SendAsync(payReq);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            var payment = await resp.Content.ReadFromJsonAsync<CreatePaymentResponse>(JsonOptions);
            Assert.Equal(PenaltyStatus.PAID, payment!.PenaltyStatus);
            Assert.Equal(0m, payment.RemainingBalance);
        }

        // 3) Second overdue return -> Waived by LibraryManager
        long lateLoan2Id;
        using (var req = AuthorizedRequest(HttpMethod.Post, "/api/loans", libToken, new { readerId, copyCode = copies[2].CopyCode }))
            lateLoan2Id = (await (await client.SendAsync(req)).Content.ReadFromJsonAsync<LoanResponse>(JsonOptions))!.LoanId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var l = await db.Loans.FirstAsync(x => x.LoanId == lateLoan2Id);
            l.DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1));
            await db.SaveChangesAsync();
        }

        long penalty2Id;
        using (var retReq = AuthorizedRequest(HttpMethod.Post, $"/api/loans/{lateLoan2Id}/return", libToken, new { conditionOnReturn = "GOOD" }))
        {
            var ret = await (await client.SendAsync(retReq)).Content.ReadFromJsonAsync<ReturnResponse>(JsonOptions);
            penalty2Id = ret!.PenaltyId!.Value;
        }

        using (var waiveReq = AuthorizedRequest(HttpMethod.Post, $"/api/penalties/{penalty2Id}/waive", mgrToken, new { reason = "First-time courtesy waiver" }))
        {
            var resp = await client.SendAsync(waiveReq);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var waived = await resp.Content.ReadFromJsonAsync<PenaltyResponse>(JsonOptions);
            Assert.Equal(PenaltyStatus.WAIVED, waived!.Status);
            Assert.Equal("First-time courtesy waiver", waived.WaiveReason);
        }
    }
}
