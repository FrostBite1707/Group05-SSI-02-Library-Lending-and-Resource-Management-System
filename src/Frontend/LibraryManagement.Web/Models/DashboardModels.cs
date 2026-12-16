namespace LibraryManagement.Web.Models;

public class DashboardResponseDto
{
    public DashboardKpiDto Kpis { get; set; } = new();
    public List<MonthlyVolumeDto> MonthlyLendingVolume { get; set; } = new();
    public List<CategorySummaryDto> GroupedByCategory { get; set; } = new();
}

public class DashboardKpiDto
{
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }
    public int AvailableCopies { get; set; }
    public int ActiveInventoryCopies { get; set; }
    public decimal AvailabilityRatePercent { get; set; }
    public decimal? AvailabilityRate { get; set; }
    public decimal AverageLoanDurationDays { get; set; }
    public decimal? AvgLoanDurationDays { get; set; }

    public decimal EffectiveAvailabilityRate =>
        AvailabilityRatePercent != 0 ? AvailabilityRatePercent : (AvailabilityRate ?? 0m);

    public decimal EffectiveAvgLoanDurationDays =>
        AverageLoanDurationDays != 0 ? AverageLoanDurationDays : (AvgLoanDurationDays ?? 0m);
}

public class MonthlyVolumeDto
{
    public string Month { get; set; } = string.Empty;
    public int LoanCount { get; set; }
}

public class CategorySummaryDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int LoanCount { get; set; }
    public int OverdueCount { get; set; }
}

public class PopularTitleDto
{
    public int BookId { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int BorrowCount { get; set; }
}

public class InactiveItemDto
{
    public int BookId { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int TotalCopies { get; set; }
    public int InactiveOrLostCopies { get; set; }
    public int LoansInPeriod { get; set; }
}

public class DashboardViewModel
{
    public const int DefaultMaxDisplayedInactiveItems = 50;

    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public int? CategoryId { get; set; }
    public List<CategoryDto> Categories { get; set; } = new();
    public DashboardResponseDto Dashboard { get; set; } = new();
    public List<PopularTitleDto> PopularTitles { get; set; } = new();
    public List<InactiveItemDto> InactiveItems { get; set; } = new();
    public int TotalInactiveItemsCount { get; set; }
    public string? ErrorMessage { get; set; }
}
