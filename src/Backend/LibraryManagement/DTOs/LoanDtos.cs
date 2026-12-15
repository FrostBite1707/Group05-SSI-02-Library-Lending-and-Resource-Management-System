using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models;

namespace LibraryManagement.DTOs;

public class CreateLoanRequest : IValidatableObject
{
    public long? ReaderId { get; set; }

    [MaxLength(20)]
    public string? CardNumber { get; set; }

    public long? CopyId { get; set; }

    [RegularExpression(@"^[A-Z0-9-]{4,30}$")]
    public string? CopyCode { get; set; }

    public long? ReservationId { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!ReaderId.HasValue && string.IsNullOrWhiteSpace(CardNumber))
        {
            yield return new ValidationResult(
                "Either ReaderId or CardNumber must be provided.",
                [nameof(ReaderId), nameof(CardNumber)]);
        }

        if (!CopyId.HasValue && string.IsNullOrWhiteSpace(CopyCode))
        {
            yield return new ValidationResult(
                "Either CopyId or CopyCode must be provided.",
                [nameof(CopyId), nameof(CopyCode)]);
        }
    }
}

public class RenewLoanRequest
{
    [MaxLength(255)]
    public string? Note { get; set; }
}

public class LoanSearchRequest : PagedRequest
{
    public long? ReaderId { get; set; }

    [RegularExpression(@"^[A-Z0-9-]{4,30}$")]
    public string? CopyCode { get; set; }

    public long? BookId { get; set; }
    public string? Status { get; set; }
    public bool? OverdueOnly { get; set; }
    public DateOnly? DueFrom { get; set; }
    public DateOnly? DueTo { get; set; }
    public DateOnly? LoanFrom { get; set; }
    public DateOnly? LoanTo { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public class LoanStatusHistoryItem
{
    public long HistoryId { get; set; }
    public long Id => HistoryId;
    public long LoanId { get; set; }
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public long? ChangedByUserId { get; set; }
    public string? ChangedBy { get; set; }
    public string? Note { get; set; }
}

public class LoanResponse
{
    public long LoanId { get; set; }
    public long Id => LoanId;
    public long ReaderId => Reader?.ReaderId ?? 0;
    public string ReaderName => Reader?.FullName ?? string.Empty;
    public long CopyId => Copy?.CopyId ?? 0;
    public string CopyCode => Copy?.CopyCode ?? string.Empty;
    public long BookId => Book?.BookId ?? 0;
    public string BookTitle => Book?.Title ?? string.Empty;
    public ReaderSummary Reader { get; set; } = null!;
    public CopySummary Copy { get; set; } = null!;
    public BookSummary Book { get; set; } = null!;
    public DateTime LoanDate { get; set; }
    public DateOnly DueDate { get; set; }
    public LoanStatus Status { get; set; }
    public int RenewalCount { get; set; }
    public int MaxRenewals { get; set; }
    public bool Overdue { get; set; }
    public int DaysOverdue { get; set; }
    public decimal AccruedPenalty { get; set; }
    public bool CanRenew { get; set; }
    public RenewBlockReason? RenewBlockReason { get; set; }
    public UserSummary IssuedBy { get; set; } = null!;
    public DateTime? ReturnedAt { get; set; }
    public DateTime? ReturnDate => ReturnedAt;
    public IReadOnlyList<LoanStatusHistoryItem> StatusHistory { get; set; } = Array.Empty<LoanStatusHistoryItem>();
}

public class RenewalResponse
{
    public long RenewalId { get; set; }
    public long LoanId { get; set; }
    public int RenewalNumber { get; set; }
    public DateOnly PreviousDueDate { get; set; }
    public DateOnly NewDueDate { get; set; }
    public DateTime RenewedAt { get; set; }
    public UserSummary ProcessedBy { get; set; } = null!;
    public int RenewalsRemaining { get; set; }
}

public class RenewalHistoryItem : RenewalResponse
{
}

