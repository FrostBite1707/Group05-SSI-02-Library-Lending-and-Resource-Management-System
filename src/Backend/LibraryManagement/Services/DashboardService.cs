using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services;

public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetSummaryAsync(CancellationToken ct = default);
    Task<LoanStatusReportResponse> GetLoanStatusReportAsync(DashboardQueryRequest query, CancellationToken ct = default);
    Task<AvailabilityReportResponse> GetAvailabilityReportAsync(DashboardQueryRequest query, CancellationToken ct = default);
    Task<MonthlyVolumeResponse> GetMonthlyVolumeAsync(DashboardQueryRequest query, CancellationToken ct = default);
    Task<PopularTitlesResponse> GetPopularTitlesAsync(DashboardQueryRequest query, CancellationToken ct = default);
    Task<InactiveItemsResponse> GetInactiveItemsAsync(int thresholdMonths, int limit, CancellationToken ct = default);
    Task<AverageLoanDurationResponse> GetAverageLoanDurationAsync(DashboardQueryRequest query, CancellationToken ct = default);
}

public class DashboardService : IDashboardService
{
    private readonly LibraryDbContext _db;

    public DashboardService(LibraryDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSummaryResponse> GetSummaryAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var todayStart = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var todayEnd = today.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var totalTitles = await _db.Books.CountAsync(ct);
        var totalCopies = await _db.Copies.CountAsync(ct);
        var activeReaders = await _db.Readers.CountAsync(r => r.Status == ReaderStatus.ACTIVE, ct);
        var activeLoans = await _db.Loans.CountAsync(l => l.Status == LoanStatus.ACTIVE, ct);
        var overdueLoans = await _db.Loans.CountAsync(l => l.Status == LoanStatus.ACTIVE && l.DueDate < today, ct);
        var pendingReservations = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.PENDING, ct);
        var unpaidPenaltyTotal = await _db.Penalties
            .Where(p => p.Status == PenaltyStatus.UNPAID || p.Status == PenaltyStatus.PARTIALLY_PAID)
            .Select(p => p.Amount - p.AmountPaid)
            .SumAsync(ct);
        var loansToday = await _db.Loans.CountAsync(l => l.LoanDate >= todayStart && l.LoanDate <= todayEnd, ct);
        var returnsToday = await _db.Returns.CountAsync(r => r.ReturnDate >= todayStart && r.ReturnDate <= todayEnd, ct);

        return new DashboardSummaryResponse
        {
            TotalTitles = totalTitles,
            TotalCopies = totalCopies,
            ActiveReaders = activeReaders,
            ActiveLoans = activeLoans,
            OverdueLoans = overdueLoans,
            PendingReservations = pendingReservations,
            UnpaidPenaltyTotal = unpaidPenaltyTotal,
            LoansToday = loansToday,
            ReturnsToday = returnsToday,
            GeneratedAt = now
        };
    }

    public async Task<LoanStatusReportResponse> GetLoanStatusReportAsync(
        DashboardQueryRequest query,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var limit = query.Limit ?? 50;

        var activeLoans = await _db.Loans.CountAsync(l => l.Status == LoanStatus.ACTIVE, ct);
        var overdueLoansQuery = _db.Loans
            .AsNoTracking()
            .Include(l => l.Reader)
            .Include(l => l.Copy)
                .ThenInclude(c => c.Book)
            .Include(l => l.Membership)
                .ThenInclude(m => m.MembershipType)
            .Where(l => l.Status == LoanStatus.ACTIVE && l.DueDate < today);

        if (query.From.HasValue)
        {
            overdueLoansQuery = overdueLoansQuery.Where(l => l.DueDate >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            overdueLoansQuery = overdueLoansQuery.Where(l => l.DueDate <= query.To.Value);
        }

        var overdueCount = await overdueLoansQuery.CountAsync(ct);
        var overdueList = await overdueLoansQuery
            .OrderBy(l => l.DueDate)
            .Take(limit)
            .ToListAsync(ct);

        var items = overdueList.Select(l =>
        {
            var (_, daysOverdue, accruedPenalty) = MappingHelpers.ComputeLoanOverdueMetrics(l, today);
            return new OverdueLoanItemDto
            {
                LoanId = l.LoanId,
                ReaderName = l.Reader.FullName,
                BookTitle = l.Copy.Book.Title,
                CopyCode = l.Copy.CopyCode,
                DueDate = l.DueDate,
                DaysOverdue = daysOverdue,
                AccruedPenalty = accruedPenalty
            };
        }).ToArray();

        return new LoanStatusReportResponse
        {
            ActiveLoans = activeLoans,
            OverdueLoans = overdueCount,
            OverdueItems = items,
            GeneratedAt = now
        };
    }

    public async Task<AvailabilityReportResponse> GetAvailabilityReportAsync(
        DashboardQueryRequest query,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var limit = query.Limit ?? 50;

        var books = await _db.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Copies)
            .OrderBy(b => b.Title)
            .Take(limit)
            .ToListAsync(ct);

        var items = books.Select(b =>
        {
            var total = b.Copies.Count;
            var available = b.Copies.Count(c => c.Status == CopyStatus.AVAILABLE);
            var onLoan = b.Copies.Count(c => c.Status == CopyStatus.ON_LOAN);
            var onHold = b.Copies.Count(c => c.Status == CopyStatus.ON_HOLD);
            var damaged = b.Copies.Count(c => c.Status == CopyStatus.DAMAGED);
            var lost = b.Copies.Count(c => c.Status == CopyStatus.LOST);
            var rate = total == 0 ? 0m : Math.Round((decimal)available / total * 100m, 2);

            return new AvailabilityReportItemDto
            {
                BookId = b.BookId,
                CategoryId = b.CategoryId,
                CategoryName = b.Category.Name,
                Title = b.Title,
                TotalCopies = total,
                Available = available,
                OnLoan = onLoan,
                OnHold = onHold,
                Damaged = damaged,
                Lost = lost,
                AvailabilityRate = rate
            };
        }).ToArray();

        return new AvailabilityReportResponse
        {
            Items = items,
            GeneratedAt = now
        };
    }

    public async Task<MonthlyVolumeResponse> GetMonthlyVolumeAsync(
        DashboardQueryRequest query,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var fromDate = (query.From ?? today.AddMonths(-11)).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toDate = (query.To ?? today).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var loanDates = await _db.Loans
            .AsNoTracking()
            .Where(l => l.LoanDate >= fromDate && l.LoanDate <= toDate)
            .Select(l => l.LoanDate)
            .ToListAsync(ct);

        var returnDates = await _db.Returns
            .AsNoTracking()
            .Where(r => r.ReturnDate >= fromDate && r.ReturnDate <= toDate)
            .Select(r => r.ReturnDate)
            .ToListAsync(ct);

        var renewalDates = await _db.Renewals
            .AsNoTracking()
            .Where(r => r.RenewedAt >= fromDate && r.RenewedAt <= toDate)
            .Select(r => r.RenewedAt)
            .ToListAsync(ct);

        var readerDates = await _db.Readers
            .AsNoTracking()
            .Where(r => r.RegisteredAt >= fromDate && r.RegisteredAt <= toDate)
            .Select(r => r.RegisteredAt)
            .ToListAsync(ct);

        var months = loanDates.Select(d => d.ToString("yyyy-MM"))
            .Concat(returnDates.Select(d => d.ToString("yyyy-MM")))
            .Concat(renewalDates.Select(d => d.ToString("yyyy-MM")))
            .Concat(readerDates.Select(d => d.ToString("yyyy-MM")))
            .Distinct()
            .OrderBy(m => m)
            .Select(m => new MonthlyVolumeItemDto
            {
                Month = m,
                Loans = loanDates.Count(d => d.ToString("yyyy-MM") == m),
                Returns = returnDates.Count(d => d.ToString("yyyy-MM") == m),
                Renewals = renewalDates.Count(d => d.ToString("yyyy-MM") == m),
                NewReaders = readerDates.Count(d => d.ToString("yyyy-MM") == m)
            })
            .ToArray();

        return new MonthlyVolumeResponse
        {
            Months = months,
            GeneratedAt = now
        };
    }

    public async Task<PopularTitlesResponse> GetPopularTitlesAsync(
        DashboardQueryRequest query,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var limit = query.Limit ?? 10;

        var loansQuery = _db.Loans.AsNoTracking();
        var reservationsQuery = _db.Reservations.AsNoTracking();

        if (query.From.HasValue)
        {
            var fromDt = query.From.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            loansQuery = loansQuery.Where(l => l.LoanDate >= fromDt);
            reservationsQuery = reservationsQuery.Where(r => r.ReservedAt >= fromDt);
        }

        if (query.To.HasValue)
        {
            var toDt = query.To.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            loansQuery = loansQuery.Where(l => l.LoanDate <= toDt);
            reservationsQuery = reservationsQuery.Where(r => r.ReservedAt <= toDt);
        }

        var loanCounts = await loansQuery
            .GroupBy(l => l.Copy.BookId)
            .Select(g => new { BookId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.BookId, x => x.Count, ct);

        var reservationCounts = await reservationsQuery
            .GroupBy(r => r.BookId)
            .Select(g => new { BookId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.BookId, x => x.Count, ct);

        var books = await _db.Books
            .AsNoTracking()
            .Include(b => b.BookAuthors)
                .ThenInclude(ba => ba.Author)
            .ToListAsync(ct);

        var ranked = books
            .Select(b => new
            {
                Book = b,
                Loans = loanCounts.GetValueOrDefault(b.BookId, 0),
                Reservations = reservationCounts.GetValueOrDefault(b.BookId, 0)
            })
            .Where(x => x.Loans > 0 || x.Reservations > 0)
            .OrderByDescending(x => x.Loans)
            .ThenByDescending(x => x.Reservations)
            .ThenBy(x => x.Book.Title)
            .Take(limit)
            .Select((x, index) => new PopularTitleItemDto
            {
                Rank = index + 1,
                BookId = x.Book.BookId,
                Title = x.Book.Title,
                Authors = x.Book.BookAuthors
                    .OrderBy(ba => ba.AuthorOrder)
                    .Select(ba => ba.Author.FullName)
                    .ToArray(),
                LoanCount = x.Loans,
                ReservationCount = x.Reservations
            })
            .ToArray();

        return new PopularTitlesResponse
        {
            Titles = ranked,
            GeneratedAt = now
        };
    }

    public async Task<InactiveItemsResponse> GetInactiveItemsAsync(
        int thresholdMonths,
        int limit,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var cutoff = now.AddMonths(-thresholdMonths);

        var copies = await _db.Copies
            .AsNoTracking()
            .Include(c => c.Book)
            .Where(c => c.Status == CopyStatus.AVAILABLE)
            .ToListAsync(ct);

        var lastLoans = await _db.Loans
            .AsNoTracking()
            .GroupBy(l => l.CopyId)
            .Select(g => new { CopyId = g.Key, LastLoan = g.Max(l => l.LoanDate) })
            .ToDictionaryAsync(x => x.CopyId, x => x.LastLoan, ct);

        var inactive = copies
            .Select(c =>
            {
                var hasLoan = lastLoans.TryGetValue(c.CopyId, out var lastLoanDt);
                var effectiveDate = hasLoan ? lastLoanDt : c.AcquiredDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                return new { Copy = c, HasLoan = hasLoan, LastLoanDt = lastLoanDt, EffectiveDate = effectiveDate };
            })
            .Where(x => x.EffectiveDate <= cutoff)
            .OrderBy(x => x.EffectiveDate)
            .Take(limit)
            .Select(x =>
            {
                DateOnly? lastLoanDate = x.HasLoan ? DateOnly.FromDateTime(x.LastLoanDt) : null;
                int? daysSince = lastLoanDate.HasValue ? today.DayNumber - lastLoanDate.Value.DayNumber : null;

                return new InactiveItemDto
                {
                    BookId = x.Copy.BookId,
                    CopyId = x.Copy.CopyId,
                    Title = x.Copy.Book.Title,
                    CopyCode = x.Copy.CopyCode,
                    LastLoanDate = lastLoanDate,
                    DaysSinceLastLoan = daysSince
                };
            })
            .ToArray();

        return new InactiveItemsResponse
        {
            ThresholdMonths = thresholdMonths,
            Items = inactive,
            GeneratedAt = now
        };
    }

    public async Task<AverageLoanDurationResponse> GetAverageLoanDurationAsync(
        DashboardQueryRequest query,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var returnsQuery = _db.Returns
            .AsNoTracking()
            .Include(r => r.Loan)
                .ThenInclude(l => l.Copy)
                    .ThenInclude(c => c.Book)
                        .ThenInclude(b => b.Category)
            .AsQueryable();

        if (query.From.HasValue)
        {
            var fromDt = query.From.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            returnsQuery = returnsQuery.Where(r => r.ReturnDate >= fromDt);
        }

        if (query.To.HasValue)
        {
            var toDt = query.To.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            returnsQuery = returnsQuery.Where(r => r.ReturnDate <= toDt);
        }

        var rows = await returnsQuery
            .Select(r => new
            {
                r.ReturnDate,
                r.Loan.LoanDate,
                CategoryName = r.Loan.Copy.Book.Category.Name
            })
            .ToListAsync(ct);

        var computed = rows.Select(r => new
        {
            r.CategoryName,
            Month = r.ReturnDate.ToString("yyyy-MM"),
            Days = Math.Max(0, (r.ReturnDate.Date - r.LoanDate.Date).TotalDays)
        }).ToList();

        var overall = computed.Count == 0 ? 0.0 : Math.Round(computed.Average(x => x.Days), 2);

        var byCategory = computed
            .GroupBy(x => x.CategoryName)
            .OrderBy(g => g.Key)
            .Select(g => new CategoryLoanDurationDto
            {
                CategoryName = g.Key,
                AverageDays = Math.Round(g.Average(x => x.Days), 2),
                LoanCount = g.Count()
            })
            .ToArray();

        var monthlyTrend = computed
            .GroupBy(x => x.Month)
            .OrderBy(g => g.Key)
            .Select(g => new MonthlyLoanDurationDto
            {
                Month = g.Key,
                AverageDays = Math.Round(g.Average(x => x.Days), 2),
                LoanCount = g.Count()
            })
            .ToArray();

        return new AverageLoanDurationResponse
        {
            OverallAverageDays = overall,
            ByCategory = byCategory,
            MonthlyTrend = monthlyTrend,
            GeneratedAt = now
        };
    }
}

