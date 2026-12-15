using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml;
using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services;

public interface IReportService
{
    Task<ReportDashboardResponse> GetDashboardAsync(
        string? fromDate,
        string? toDate,
        long? categoryId,
        CancellationToken ct = default);

    Task<IReadOnlyList<PopularTitleReportDto>> GetPopularTitlesAsync(
        string? fromDate,
        string? toDate,
        long? categoryId,
        int top = 5,
        CancellationToken ct = default);

    Task<IReadOnlyList<InactiveItemReportDto>> GetInactiveItemsAsync(
        string? fromDate,
        string? toDate,
        long? categoryId,
        CancellationToken ct = default);

    Task<IReadOnlyList<ReportDrillDownLoanDto>> GetDrillDownAsync(
        string? dimension,
        string? value,
        string? fromDate,
        string? toDate,
        long? categoryId,
        CancellationToken ct = default);

    Task<IReadOnlyList<ReportDrillDownLoanDto>> GetDrillDownAsync(
        string? dimension,
        string? value,
        string? fromDate,
        string? toDate,
        long? categoryId,
        int maxRows,
        CancellationToken ct = default);

    Task<ReportExportFile> ExportReportAsync(
        string format,
        string? fromDate,
        string? toDate,
        long? categoryId,
        CancellationToken ct = default);

    Task<ReportExportFile> ExportReportAsync(
        string format,
        string? fromDate,
        string? toDate,
        long? categoryId,
        int maxRows,
        CancellationToken ct = default);
}

public class ReportService : IReportService
{
    public const int MaxReportRows = 5000;

    private static readonly JsonSerializerOptions ExportJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly LibraryDbContext _db;

    public ReportService(LibraryDbContext db)
    {
        _db = db;
    }

    public async Task<ReportDashboardResponse> GetDashboardAsync(
        string? fromDate,
        string? toDate,
        long? categoryId,
        CancellationToken ct = default)
    {
        var window = ResolveDateWindow(fromDate, toDate);
        return await BuildDashboardCoreAsync(window, categoryId, ct);
    }

    public async Task<IReadOnlyList<PopularTitleReportDto>> GetPopularTitlesAsync(
        string? fromDate,
        string? toDate,
        long? categoryId,
        int top = 5,
        CancellationToken ct = default)
    {
        var window = ResolveDateWindow(fromDate, toDate);
        if (top is < 1 or > 100)
        {
            throw ApiException.BadRequest("INVALID_TOP_LIMIT", "Parameter 'top' must be between 1 and 100.");
        }

        return await BuildPopularTitlesCoreAsync(window, categoryId, top, ct);
    }

    public async Task<IReadOnlyList<InactiveItemReportDto>> GetInactiveItemsAsync(
        string? fromDate,
        string? toDate,
        long? categoryId,
        CancellationToken ct = default)
    {
        var window = ResolveDateWindow(fromDate, toDate);
        return await BuildInactiveItemsCoreAsync(window, categoryId, MaxReportRows, ct);
    }

    public Task<IReadOnlyList<ReportDrillDownLoanDto>> GetDrillDownAsync(
        string? dimension,
        string? value,
        string? fromDate,
        string? toDate,
        long? categoryId,
        CancellationToken ct = default) =>
        GetDrillDownAsync(dimension, value, fromDate, toDate, categoryId, MaxReportRows, ct);

    public async Task<IReadOnlyList<ReportDrillDownLoanDto>> GetDrillDownAsync(
        string? dimension,
        string? value,
        string? fromDate,
        string? toDate,
        long? categoryId,
        int maxRows,
        CancellationToken ct = default)
    {
        var window = ResolveDateWindow(fromDate, toDate);

        if (maxRows is < 1 or > MaxReportRows)
        {
            throw ApiException.BadRequest(
                "INVALID_MAX_ROWS",
                $"Parameter 'maxRows' must be between 1 and {MaxReportRows}.");
        }

        if (string.IsNullOrWhiteSpace(dimension))
        {
            throw ApiException.BadRequest("INVALID_DIMENSION", "Parameter 'dimension' is required.");
        }

        var normalizedDimension = dimension.Trim().ToLowerInvariant();
        var query = BuildLoanDetailQuery();

        if (categoryId.HasValue)
        {
            query = query.Where(l => l.Copy.Book.CategoryId == categoryId.Value);
        }

        switch (normalizedDimension)
        {
            case "active":
                query = query.Where(l => l.Status == LoanStatus.ACTIVE && l.Return == null);
                break;

            case "overdue":
                query = query.Where(l =>
                    l.Status == LoanStatus.ACTIVE &&
                    l.Return == null &&
                    l.DueDate < window.Today);
                break;

            case "returned":
                query = query.Where(l =>
                    l.Return != null &&
                    l.Return.ReturnDate >= window.FromUtc &&
                    l.Return.ReturnDate <= window.ToUtc);
                break;

            case "category":
                if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var targetCategoryId))
                {
                    throw ApiException.BadRequest(
                        "INVALID_DRILLDOWN_VALUE",
                        "Parameter 'value' must be a valid numeric categoryId for dimension 'category'.");
                }

                query = query.Where(l =>
                    l.Copy.Book.CategoryId == targetCategoryId &&
                    l.LoanDate >= window.FromUtc &&
                    l.LoanDate <= window.ToUtc);
                break;

            case "month":
                if (string.IsNullOrWhiteSpace(value) ||
                    !DateOnly.TryParseExact(
                        value.Trim() + "-01",
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var monthStart))
                {
                    throw ApiException.BadRequest(
                        "INVALID_DRILLDOWN_VALUE",
                        "Parameter 'value' must be in 'yyyy-MM' format for dimension 'month'.");
                }

                var monthStartUtc = monthStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var monthEndUtc = monthStart.AddMonths(1).AddDays(-1).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

                var effectiveFrom = monthStartUtc > window.FromUtc ? monthStartUtc : window.FromUtc;
                var effectiveTo = monthEndUtc < window.ToUtc ? monthEndUtc : window.ToUtc;

                if (effectiveFrom > effectiveTo)
                {
                    return Array.Empty<ReportDrillDownLoanDto>();
                }

                query = query.Where(l => l.LoanDate >= effectiveFrom && l.LoanDate <= effectiveTo);
                break;

            case "book":
                if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var targetBookId))
                {
                    throw ApiException.BadRequest(
                        "INVALID_DRILLDOWN_VALUE",
                        "Parameter 'value' must be a valid numeric bookId for dimension 'book'.");
                }

                query = query.Where(l =>
                    l.Copy.BookId == targetBookId &&
                    l.LoanDate >= window.FromUtc &&
                    l.LoanDate <= window.ToUtc);
                break;

            default:
                throw ApiException.BadRequest(
                    "INVALID_DIMENSION",
                    "Parameter 'dimension' must be one of: active, overdue, returned, category, month, book.");
        }

        var loans = await query
            .OrderByDescending(l => l.LoanDate)
            .ThenByDescending(l => l.LoanId)
            .Take(maxRows)
            .Select(l => new
            {
                l.LoanId,
                l.ReaderId,
                ReaderName = l.Reader.FullName,
                l.CopyId,
                l.Copy.CopyCode,
                l.Copy.BookId,
                BookTitle = l.Copy.Book.Title,
                l.LoanDate,
                l.DueDate,
                ReturnDate = l.Return != null ? (DateTime?)l.Return.ReturnDate : null,
                l.Status,
                l.RenewalCount
            })
            .ToListAsync(ct);

        return loans.Select(loan => new ReportDrillDownLoanDto
        {
            Id = loan.LoanId,
            ReaderId = loan.ReaderId,
            ReaderName = loan.ReaderName,
            CopyId = loan.CopyId,
            CopyCode = loan.CopyCode,
            BookId = loan.BookId,
            BookTitle = loan.BookTitle,
            LoanDate = DateTime.SpecifyKind(loan.LoanDate, DateTimeKind.Utc),
            DueDate = loan.DueDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            ReturnDate = loan.ReturnDate.HasValue
                ? DateTime.SpecifyKind(loan.ReturnDate.Value, DateTimeKind.Utc)
                : null,
            Status = loan.ReturnDate is null && loan.Status == LoanStatus.ACTIVE && loan.DueDate < window.Today
                ? "Overdue"
                : loan.Status switch
                {
                    LoanStatus.ACTIVE => "Active",
                    LoanStatus.RETURNED => "Returned",
                    LoanStatus.LOST => "Lost",
                    _ => loan.Status.ToString()
                },
            RenewalCount = loan.RenewalCount
        }).ToArray();
    }

    public Task<ReportExportFile> ExportReportAsync(
        string format,
        string? fromDate,
        string? toDate,
        long? categoryId,
        CancellationToken ct = default) =>
        ExportReportAsync(format, fromDate, toDate, categoryId, MaxReportRows, ct);

    public async Task<ReportExportFile> ExportReportAsync(
        string format,
        string? fromDate,
        string? toDate,
        long? categoryId,
        int maxRows,
        CancellationToken ct = default)
    {
        var window = ResolveDateWindow(fromDate, toDate);

        if (maxRows is < 1 or > MaxReportRows)
        {
            throw ApiException.BadRequest(
                "INVALID_MAX_ROWS",
                $"Parameter 'maxRows' must be between 1 and {MaxReportRows}.");
        }

        var normalizedFormat = string.IsNullOrWhiteSpace(format)
            ? "csv"
            : format.Trim().ToLowerInvariant();

        if (normalizedFormat is not ("csv" or "json" or "xml"))
        {
            throw ApiException.BadRequest(
                "INVALID_EXPORT_FORMAT",
                "Parameter 'format' must be one of: csv, json, xml.");
        }

        var dashboard = await BuildDashboardCoreAsync(window, categoryId, ct);
        var popularTitles = await BuildPopularTitlesCoreAsync(window, categoryId, 5, ct);
        var inactiveItems = await BuildInactiveItemsCoreAsync(window, categoryId, maxRows, ct);

        var payload = new ReportExportPayload
        {
            FromDate = window.From,
            ToDate = window.To,
            CategoryId = categoryId,
            GeneratedAt = DateTime.UtcNow,
            Kpis = dashboard.Kpis,
            MonthlyLendingVolume = dashboard.MonthlyLendingVolume,
            GroupedByCategory = dashboard.GroupedByCategory,
            PopularTitles = popularTitles,
            InactiveItems = inactiveItems
        };

        var filePrefix = $"library-report-{window.From:yyyyMMdd}-{window.To:yyyyMMdd}";

        return normalizedFormat switch
        {
            "json" => new ReportExportFile(
                JsonSerializer.SerializeToUtf8Bytes(payload, ExportJsonOptions),
                "application/json; charset=utf-8",
                $"{filePrefix}.json"),
            "xml" => new ReportExportFile(
                await SerializeReportXmlAsync(payload),
                "application/xml; charset=utf-8",
                $"{filePrefix}.xml"),
            _ => new ReportExportFile(
                SerializeReportCsv(payload),
                "text/csv; charset=utf-8",
                $"{filePrefix}.csv")
        };
    }

    private async Task<ReportDashboardResponse> BuildDashboardCoreAsync(
        DateWindow window,
        long? categoryId,
        CancellationToken ct)
    {
        var activeLoansQuery = _db.Loans
            .AsNoTracking()
            .Where(l => l.Status == LoanStatus.ACTIVE && l.Return == null);

        var copiesQuery = _db.Copies.AsNoTracking();

        var periodLoansQuery = _db.Loans
            .AsNoTracking()
            .Where(l => l.LoanDate >= window.FromUtc && l.LoanDate <= window.ToUtc);

        var periodReturnsQuery = _db.Returns
            .AsNoTracking()
            .Where(r => r.ReturnDate >= window.FromUtc && r.ReturnDate <= window.ToUtc);

        if (categoryId.HasValue)
        {
            var catId = categoryId.Value;
            activeLoansQuery = activeLoansQuery.Where(l => l.Copy.Book.CategoryId == catId);
            copiesQuery = copiesQuery.Where(c => c.Book.CategoryId == catId);
            periodLoansQuery = periodLoansQuery.Where(l => l.Copy.Book.CategoryId == catId);
            periodReturnsQuery = periodReturnsQuery.Where(r => r.Loan.Copy.Book.CategoryId == catId);
        }

        var activeLoans = await activeLoansQuery.CountAsync(ct);
        var overdueLoans = await activeLoansQuery.CountAsync(l => l.DueDate < window.Today, ct);

        var availableCopies = await copiesQuery.CountAsync(c => c.Status == CopyStatus.AVAILABLE, ct);
        var activeInventoryCopies = await copiesQuery.CountAsync(
            c => c.Status != CopyStatus.LOST && c.Status != CopyStatus.WITHDRAWN,
            ct);

        var availabilityRatePercent = activeInventoryCopies == 0
            ? 0m
            : Math.Round((decimal)availableCopies * 100m / activeInventoryCopies, 2);

        double averageLoanDurationDays;
        if (_db.Database.IsSqlServer())
        {
            var avgDays = await periodReturnsQuery
                .Select(r => (double?)(EF.Functions.DateDiffMinute(r.Loan.LoanDate, r.ReturnDate) <= 0
                    ? 0.0
                    : EF.Functions.DateDiffMinute(r.Loan.LoanDate, r.ReturnDate) / 1440.0))
                .AverageAsync(ct);

            averageLoanDurationDays = avgDays.HasValue ? Math.Round(avgDays.Value, 2) : 0.0;
        }
        else
        {
            var returnedDurations = await periodReturnsQuery
                .Select(r => new { r.ReturnDate, r.Loan.LoanDate })
                .ToListAsync(ct);

            averageLoanDurationDays = returnedDurations.Count == 0
                ? 0.0
                : Math.Round(
                    returnedDurations.Average(r => Math.Max(0.0, (r.ReturnDate - r.LoanDate).TotalHours / 24.0)),
                    2);
        }

        var monthlyGrouped = await periodLoansQuery
            .GroupBy(l => new { l.LoanDate.Year, l.LoanDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToListAsync(ct);

        var monthlyLendingVolume = monthlyGrouped
            .Select(x => new MonthlyLendingVolumeDto
            {
                Month = $"{x.Year:D4}-{x.Month:D2}",
                LoanCount = x.Count
            })
            .ToArray();

        var categoriesQuery = _db.Categories.AsNoTracking();
        if (categoryId.HasValue)
        {
            categoriesQuery = categoriesQuery.Where(c => c.CategoryId == categoryId.Value);
        }

        var categories = await categoriesQuery
            .OrderBy(c => c.Name)
            .Select(c => new { c.CategoryId, c.Name })
            .ToListAsync(ct);

        var copyCountsByCat = await copiesQuery
            .GroupBy(c => c.Book.CategoryId)
            .Select(g => new
            {
                CategoryId = g.Key,
                TotalCopies = g.Count(c => c.Status != CopyStatus.LOST && c.Status != CopyStatus.WITHDRAWN),
                AvailableCopies = g.Count(c => c.Status == CopyStatus.AVAILABLE)
            })
            .ToDictionaryAsync(
                x => x.CategoryId,
                x => (x.TotalCopies, x.AvailableCopies),
                ct);

        var loanCountsByCat = await periodLoansQuery
            .GroupBy(l => l.Copy.Book.CategoryId)
            .Select(g => new { CategoryId = g.Key, LoanCount = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.LoanCount, ct);

        var overdueCountsByCat = await activeLoansQuery
            .Where(l => l.DueDate < window.Today)
            .GroupBy(l => l.Copy.Book.CategoryId)
            .Select(g => new { CategoryId = g.Key, OverdueCount = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.OverdueCount, ct);

        var groupedByCategory = categories
            .Select(cat =>
            {
                var hasCopyStats = copyCountsByCat.TryGetValue(cat.CategoryId, out var copyStats);
                return new CategorySummaryReportDto
                {
                    CategoryId = cat.CategoryId,
                    CategoryName = cat.Name,
                    TotalCopies = hasCopyStats ? copyStats.TotalCopies : 0,
                    AvailableCopies = hasCopyStats ? copyStats.AvailableCopies : 0,
                    LoanCount = loanCountsByCat.GetValueOrDefault(cat.CategoryId, 0),
                    OverdueCount = overdueCountsByCat.GetValueOrDefault(cat.CategoryId, 0)
                };
            })
            .ToArray();

        return new ReportDashboardResponse
        {
            Kpis = new ReportKpisDto
            {
                ActiveLoans = activeLoans,
                OverdueLoans = overdueLoans,
                AvailableCopies = availableCopies,
                ActiveInventoryCopies = activeInventoryCopies,
                AvailabilityRatePercent = availabilityRatePercent,
                AverageLoanDurationDays = averageLoanDurationDays
            },
            MonthlyLendingVolume = monthlyLendingVolume,
            GroupedByCategory = groupedByCategory
        };
    }

    private async Task<IReadOnlyList<PopularTitleReportDto>> BuildPopularTitlesCoreAsync(
        DateWindow window,
        long? categoryId,
        int top,
        CancellationToken ct)
    {
        var loansQuery = _db.Loans
            .AsNoTracking()
            .Where(l => l.LoanDate >= window.FromUtc && l.LoanDate <= window.ToUtc);

        if (categoryId.HasValue)
        {
            loansQuery = loansQuery.Where(l => l.Copy.Book.CategoryId == categoryId.Value);
        }

        return await loansQuery
            .GroupBy(l => new
            {
                l.Copy.BookId,
                l.Copy.Book.Isbn,
                l.Copy.Book.Title,
                CategoryName = l.Copy.Book.Category.Name
            })
            .Select(g => new PopularTitleReportDto
            {
                BookId = g.Key.BookId,
                Isbn = g.Key.Isbn,
                Title = g.Key.Title,
                CategoryName = g.Key.CategoryName,
                BorrowCount = g.Count()
            })
            .OrderByDescending(x => x.BorrowCount)
            .ThenBy(x => x.Title)
            .Take(top)
            .ToListAsync(ct);
    }

    private async Task<IReadOnlyList<InactiveItemReportDto>> BuildInactiveItemsCoreAsync(
        DateWindow window,
        long? categoryId,
        int maxRows,
        CancellationToken ct)
    {
        var booksQuery = _db.Books.AsNoTracking();

        if (categoryId.HasValue)
        {
            var catId = categoryId.Value;
            booksQuery = booksQuery.Where(b => b.CategoryId == catId);
        }

        return await booksQuery
            .Select(b => new InactiveItemReportDto
            {
                BookId = b.BookId,
                Isbn = b.Isbn,
                Title = b.Title,
                CategoryName = b.Category.Name,
                TotalCopies = b.Copies.Count,
                InactiveOrLostCopies = b.Copies.Count(c =>
                    c.Status == CopyStatus.WITHDRAWN ||
                    c.Status == CopyStatus.LOST ||
                    c.Status == CopyStatus.DAMAGED),
                LoansInPeriod = b.Copies
                    .SelectMany(c => c.Loans)
                    .Count(l => l.LoanDate >= window.FromUtc && l.LoanDate <= window.ToUtc)
            })
            .Where(b => b.LoansInPeriod == 0 || b.InactiveOrLostCopies > 0)
            .OrderBy(b => b.LoansInPeriod)
            .ThenByDescending(b => b.InactiveOrLostCopies)
            .ThenByDescending(b => b.TotalCopies)
            .ThenBy(b => b.Title)
            .Take(maxRows)
            .ToListAsync(ct);
    }

    private IQueryable<Loan> BuildLoanDetailQuery() =>
        _db.Loans
            .AsNoTracking()
            .Include(l => l.Reader)
            .Include(l => l.Copy)
                .ThenInclude(c => c.Book)
            .Include(l => l.Return);

    private static DateWindow ResolveDateWindow(string? rawFromDate, string? rawToDate)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var parsedFrom = ParseOptionalDate(rawFromDate, "fromDate");
        var parsedTo = ParseOptionalDate(rawToDate, "toDate");

        var to = parsedTo ?? today;
        var from = parsedFrom ?? to.AddMonths(-6);

        if (from > to)
        {
            throw ApiException.BadRequest(
                "INVALID_DATE_RANGE",
                "'fromDate' cannot be greater than 'toDate'.");
        }

        return new DateWindow(
            today,
            from,
            to,
            from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            to.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));
    }

    private static DateOnly? ParseOptionalDate(string? rawValue, string paramName)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return null;
        }

        var trimmed = rawValue.Trim();
        if (DateOnly.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var exactDate))
        {
            return exactDate;
        }

        if (DateTimeOffset.TryParse(
                trimmed,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var dto))
        {
            return DateOnly.FromDateTime(dto.UtcDateTime);
        }

        throw ApiException.BadRequest(
            "INVALID_DATE",
            $"Invalid date format for '{paramName}'. Expected yyyy-MM-dd or ISO-8601 UTC.");
    }

    private static byte[] SerializeReportCsv(ReportExportPayload payload)
    {
        var sb = new StringBuilder();

        sb.AppendLine("Section,KeyOrId,NameOrTitle,Metric1,Metric2,Metric3,Metric4");
        sb.AppendLine(CsvRow("Metadata", "FromDate", payload.FromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty, string.Empty));
        sb.AppendLine(CsvRow("Metadata", "ToDate", payload.ToDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty, string.Empty));
        sb.AppendLine(CsvRow("Metadata", "CategoryId", payload.CategoryId?.ToString(CultureInfo.InvariantCulture) ?? "All", string.Empty, string.Empty, string.Empty, string.Empty));
        sb.AppendLine(CsvRow("Metadata", "GeneratedAt", payload.GeneratedAt.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty, string.Empty));

        sb.AppendLine(CsvRow("KPI", "ActiveLoans", "Active Loans", payload.Kpis.ActiveLoans.ToString(CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty));
        sb.AppendLine(CsvRow("KPI", "OverdueLoans", "Overdue Loans", payload.Kpis.OverdueLoans.ToString(CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty));
        sb.AppendLine(CsvRow("KPI", "AvailableCopies", "Available Copies", payload.Kpis.AvailableCopies.ToString(CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty));
        sb.AppendLine(CsvRow("KPI", "ActiveInventoryCopies", "Active Inventory Copies", payload.Kpis.ActiveInventoryCopies.ToString(CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty));
        sb.AppendLine(CsvRow("KPI", "AvailabilityRatePercent", "Availability Rate (%)", payload.Kpis.AvailabilityRatePercent.ToString("0.##", CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty));
        sb.AppendLine(CsvRow("KPI", "AverageLoanDurationDays", "Average Loan Duration (Days)", payload.Kpis.AverageLoanDurationDays.ToString("0.##", CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty));

        foreach (var month in payload.MonthlyLendingVolume)
        {
            sb.AppendLine(CsvRow("MonthlyLendingVolume", month.Month, "LoanCount", month.LoanCount.ToString(CultureInfo.InvariantCulture), string.Empty, string.Empty, string.Empty));
        }

        foreach (var cat in payload.GroupedByCategory)
        {
            sb.AppendLine(CsvRow(
                "CategorySummary",
                cat.CategoryId.ToString(CultureInfo.InvariantCulture),
                cat.CategoryName,
                cat.TotalCopies.ToString(CultureInfo.InvariantCulture),
                cat.AvailableCopies.ToString(CultureInfo.InvariantCulture),
                cat.LoanCount.ToString(CultureInfo.InvariantCulture),
                cat.OverdueCount.ToString(CultureInfo.InvariantCulture)));
        }

        foreach (var title in payload.PopularTitles)
        {
            sb.AppendLine(CsvRow(
                "PopularTitle",
                title.BookId.ToString(CultureInfo.InvariantCulture),
                title.Title,
                title.Isbn,
                title.CategoryName,
                title.BorrowCount.ToString(CultureInfo.InvariantCulture),
                string.Empty));
        }

        foreach (var inactive in payload.InactiveItems)
        {
            sb.AppendLine(CsvRow(
                "InactiveItem",
                inactive.BookId.ToString(CultureInfo.InvariantCulture),
                inactive.Title,
                inactive.Isbn,
                inactive.TotalCopies.ToString(CultureInfo.InvariantCulture),
                inactive.InactiveOrLostCopies.ToString(CultureInfo.InvariantCulture),
                inactive.LoansInPeriod.ToString(CultureInfo.InvariantCulture)));
        }

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(sb.ToString());
    }

    private static string CsvRow(params string[] fields) =>
        string.Join(',', fields.Select(EscapeCsv));

    private static string EscapeCsv(string? value)
    {
        var text = value ?? string.Empty;
        if (NeedsFormulaNeutralization(text))
        {
            text = "'" + text;
        }

        if (text.Contains(',') || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
        {
            return $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        return text;
    }

    private static bool NeedsFormulaNeutralization(string text)
    {
        if (text.Length == 0)
        {
            return false;
        }

        if (IsFormulaTriggerChar(text[0]))
        {
            return true;
        }

        var trimmed = text.TrimStart();
        return trimmed.Length > 0 && IsFormulaTriggerChar(trimmed[0]);
    }

    private static bool IsFormulaTriggerChar(char c) =>
        c is '=' or '+' or '-' or '@' or '\t' or '\r';

    private static async Task<byte[]> SerializeReportXmlAsync(ReportExportPayload payload)
    {
        using var ms = new MemoryStream();
        var writerSettings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            Indent = true,
            Async = true
        };

        await using (var writer = XmlWriter.Create(ms, writerSettings))
        {
            await writer.WriteStartDocumentAsync();
            await writer.WriteStartElementAsync(null, "LibraryReport", null);
            await writer.WriteAttributeStringAsync(null, "fromDate", null, payload.FromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            await writer.WriteAttributeStringAsync(null, "toDate", null, payload.ToDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            if (payload.CategoryId.HasValue)
            {
                await writer.WriteAttributeStringAsync(null, "categoryId", null, payload.CategoryId.Value.ToString(CultureInfo.InvariantCulture));
            }
            await writer.WriteAttributeStringAsync(null, "generatedAt", null, payload.GeneratedAt.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));

            await writer.WriteStartElementAsync(null, "Kpis", null);
            await writer.WriteElementStringAsync(null, "ActiveLoans", null, payload.Kpis.ActiveLoans.ToString(CultureInfo.InvariantCulture));
            await writer.WriteElementStringAsync(null, "OverdueLoans", null, payload.Kpis.OverdueLoans.ToString(CultureInfo.InvariantCulture));
            await writer.WriteElementStringAsync(null, "AvailableCopies", null, payload.Kpis.AvailableCopies.ToString(CultureInfo.InvariantCulture));
            await writer.WriteElementStringAsync(null, "ActiveInventoryCopies", null, payload.Kpis.ActiveInventoryCopies.ToString(CultureInfo.InvariantCulture));
            await writer.WriteElementStringAsync(null, "AvailabilityRatePercent", null, payload.Kpis.AvailabilityRatePercent.ToString("0.##", CultureInfo.InvariantCulture));
            await writer.WriteElementStringAsync(null, "AverageLoanDurationDays", null, payload.Kpis.AverageLoanDurationDays.ToString("0.##", CultureInfo.InvariantCulture));
            await writer.WriteEndElementAsync();

            await writer.WriteStartElementAsync(null, "MonthlyLendingVolume", null);
            foreach (var item in payload.MonthlyLendingVolume)
            {
                await writer.WriteStartElementAsync(null, "MonthEntry", null);
                await writer.WriteAttributeStringAsync(null, "month", null, item.Month);
                await writer.WriteAttributeStringAsync(null, "loanCount", null, item.LoanCount.ToString(CultureInfo.InvariantCulture));
                await writer.WriteEndElementAsync();
            }
            await writer.WriteEndElementAsync();

            await writer.WriteStartElementAsync(null, "GroupedByCategory", null);
            foreach (var cat in payload.GroupedByCategory)
            {
                await writer.WriteStartElementAsync(null, "Category", null);
                await writer.WriteAttributeStringAsync(null, "categoryId", null, cat.CategoryId.ToString(CultureInfo.InvariantCulture));
                await writer.WriteElementStringAsync(null, "CategoryName", null, cat.CategoryName);
                await writer.WriteElementStringAsync(null, "TotalCopies", null, cat.TotalCopies.ToString(CultureInfo.InvariantCulture));
                await writer.WriteElementStringAsync(null, "AvailableCopies", null, cat.AvailableCopies.ToString(CultureInfo.InvariantCulture));
                await writer.WriteElementStringAsync(null, "LoanCount", null, cat.LoanCount.ToString(CultureInfo.InvariantCulture));
                await writer.WriteElementStringAsync(null, "OverdueCount", null, cat.OverdueCount.ToString(CultureInfo.InvariantCulture));
                await writer.WriteEndElementAsync();
            }
            await writer.WriteEndElementAsync();

            await writer.WriteStartElementAsync(null, "PopularTitles", null);
            foreach (var title in payload.PopularTitles)
            {
                await writer.WriteStartElementAsync(null, "Title", null);
                await writer.WriteAttributeStringAsync(null, "bookId", null, title.BookId.ToString(CultureInfo.InvariantCulture));
                await writer.WriteElementStringAsync(null, "ISBN", null, title.Isbn);
                await writer.WriteElementStringAsync(null, "Name", null, title.Title);
                await writer.WriteElementStringAsync(null, "CategoryName", null, title.CategoryName);
                await writer.WriteElementStringAsync(null, "BorrowCount", null, title.BorrowCount.ToString(CultureInfo.InvariantCulture));
                await writer.WriteEndElementAsync();
            }
            await writer.WriteEndElementAsync();

            await writer.WriteStartElementAsync(null, "InactiveItems", null);
            foreach (var inactive in payload.InactiveItems)
            {
                await writer.WriteStartElementAsync(null, "Book", null);
                await writer.WriteAttributeStringAsync(null, "bookId", null, inactive.BookId.ToString(CultureInfo.InvariantCulture));
                await writer.WriteElementStringAsync(null, "ISBN", null, inactive.Isbn);
                await writer.WriteElementStringAsync(null, "Title", null, inactive.Title);
                await writer.WriteElementStringAsync(null, "CategoryName", null, inactive.CategoryName);
                await writer.WriteElementStringAsync(null, "TotalCopies", null, inactive.TotalCopies.ToString(CultureInfo.InvariantCulture));
                await writer.WriteElementStringAsync(null, "InactiveOrLostCopies", null, inactive.InactiveOrLostCopies.ToString(CultureInfo.InvariantCulture));
                await writer.WriteElementStringAsync(null, "LoansInPeriod", null, inactive.LoansInPeriod.ToString(CultureInfo.InvariantCulture));
                await writer.WriteEndElementAsync();
            }
            await writer.WriteEndElementAsync();

            await writer.WriteEndElementAsync(); // LibraryReport
            await writer.WriteEndDocumentAsync();
            await writer.FlushAsync();
        }

        return ms.ToArray();
    }

    private sealed record DateWindow(
        DateOnly Today,
        DateOnly From,
        DateOnly To,
        DateTime FromUtc,
        DateTime ToUtc);
}
