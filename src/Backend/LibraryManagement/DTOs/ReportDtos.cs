namespace LibraryManagement.DTOs;

public class ReportDashboardResponse
{
    public ReportKpisDto Kpis { get; set; } = new();
    public IReadOnlyList<MonthlyLendingVolumeDto> MonthlyLendingVolume { get; set; } = Array.Empty<MonthlyLendingVolumeDto>();
    public IReadOnlyList<CategorySummaryReportDto> GroupedByCategory { get; set; } = Array.Empty<CategorySummaryReportDto>();
}

public class ReportKpisDto
{
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }
    public int AvailableCopies { get; set; }
    public int ActiveInventoryCopies { get; set; }
    public decimal AvailabilityRatePercent { get; set; }
    public double AverageLoanDurationDays { get; set; }
}

public class MonthlyLendingVolumeDto
{
    public string Month { get; set; } = string.Empty;
    public int LoanCount { get; set; }
}

public class CategorySummaryReportDto
{
    public long CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int LoanCount { get; set; }
    public int OverdueCount { get; set; }
}

public class PopularTitleReportDto
{
    public long BookId { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int BorrowCount { get; set; }
}

public class InactiveItemReportDto
{
    public long BookId { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int TotalCopies { get; set; }
    public int InactiveOrLostCopies { get; set; }
    public int LoansInPeriod { get; set; }
}

public class ReportDrillDownLoanDto
{
    public long Id { get; set; }
    public long ReaderId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public long CopyId { get; set; }
    public string CopyCode { get; set; } = string.Empty;
    public long BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public DateTime LoanDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int RenewalCount { get; set; }
}

public class ReportExportPayload
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public long? CategoryId { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public ReportKpisDto Kpis { get; set; } = new();
    public IReadOnlyList<MonthlyLendingVolumeDto> MonthlyLendingVolume { get; set; } = Array.Empty<MonthlyLendingVolumeDto>();
    public IReadOnlyList<CategorySummaryReportDto> GroupedByCategory { get; set; } = Array.Empty<CategorySummaryReportDto>();
    public IReadOnlyList<PopularTitleReportDto> PopularTitles { get; set; } = Array.Empty<PopularTitleReportDto>();
    public IReadOnlyList<InactiveItemReportDto> InactiveItems { get; set; } = Array.Empty<InactiveItemReportDto>();
}

public sealed record ReportExportFile(byte[] Content, string ContentType, string FileName);
