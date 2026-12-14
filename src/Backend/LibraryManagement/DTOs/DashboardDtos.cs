using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.DTOs;

public class DashboardQueryRequest
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }

    [Range(1, 100)]
    public int? Limit { get; set; }
}

public class DashboardSummaryResponse
{
    public int TotalTitles { get; set; }
    public int TotalCopies { get; set; }
    public int ActiveReaders { get; set; }
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }
    public int PendingReservations { get; set; }
    public decimal UnpaidPenaltyTotal { get; set; }
    public int LoansToday { get; set; }
    public int ReturnsToday { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class LoanStatusReportResponse
{
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }
    public IReadOnlyList<OverdueLoanItemDto> OverdueItems { get; set; } = Array.Empty<OverdueLoanItemDto>();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class OverdueLoanItemDto
{
    public long LoanId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public string BookTitle { get; set; } = string.Empty;
    public string CopyCode { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public int DaysOverdue { get; set; }
    public decimal AccruedPenalty { get; set; }
}

public class AvailabilityReportResponse
{
    public IReadOnlyList<AvailabilityReportItemDto> Items { get; set; } = Array.Empty<AvailabilityReportItemDto>();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class AvailabilityReportItemDto
{
    public long? BookId { get; set; }
    public long? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string Title { get; set; } = string.Empty;
    public int TotalCopies { get; set; }
    public int Available { get; set; }
    public int OnLoan { get; set; }
    public int OnHold { get; set; }
    public int Damaged { get; set; }
    public int Lost { get; set; }
    public decimal AvailabilityRate { get; set; }
}

public class MonthlyVolumeResponse
{
    public IReadOnlyList<MonthlyVolumeItemDto> Months { get; set; } = Array.Empty<MonthlyVolumeItemDto>();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class MonthlyVolumeItemDto
{
    public string Month { get; set; } = string.Empty;
    public int Loans { get; set; }
    public int Returns { get; set; }
    public int Renewals { get; set; }
    public int NewReaders { get; set; }
}

public class PopularTitlesResponse
{
    public IReadOnlyList<PopularTitleItemDto> Titles { get; set; } = Array.Empty<PopularTitleItemDto>();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class PopularTitleItemDto
{
    public int Rank { get; set; }
    public long BookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public IReadOnlyList<string> Authors { get; set; } = Array.Empty<string>();
    public int LoanCount { get; set; }
    public int ReservationCount { get; set; }
}

public class InactiveItemsResponse
{
    public int ThresholdMonths { get; set; }
    public IReadOnlyList<InactiveItemDto> Items { get; set; } = Array.Empty<InactiveItemDto>();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class InactiveItemDto
{
    public long? BookId { get; set; }
    public long? CopyId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? CopyCode { get; set; }
    public DateOnly? LastLoanDate { get; set; }
    public int? DaysSinceLastLoan { get; set; }
}

public class AverageLoanDurationResponse
{
    public double OverallAverageDays { get; set; }
    public IReadOnlyList<CategoryLoanDurationDto> ByCategory { get; set; } = Array.Empty<CategoryLoanDurationDto>();
    public IReadOnlyList<MonthlyLoanDurationDto>? MonthlyTrend { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class CategoryLoanDurationDto
{
    public string CategoryName { get; set; } = string.Empty;
    public double AverageDays { get; set; }
    public int LoanCount { get; set; }
}

public class MonthlyLoanDurationDto
{
    public string Month { get; set; } = string.Empty;
    public double AverageDays { get; set; }
    public int LoanCount { get; set; }
}

