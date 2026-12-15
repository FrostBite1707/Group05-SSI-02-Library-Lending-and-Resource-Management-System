using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models;

namespace LibraryManagement.DTOs;

public class ReturnLoanRequest
{
    public long? LoanId { get; set; }

    [RegularExpression(@"^[A-Z0-9-]{4,30}$")]
    public string? CopyCode { get; set; }

    public ReturnCondition? ConditionOnReturn { get; set; }

    [MaxLength(255)]
    public string? ConditionNote { get; set; }

    [MaxLength(255)]
    public string? Notes { get; set; }

    public ReturnCondition ResolveCondition()
    {
        if (ConditionOnReturn.HasValue)
        {
            return ConditionOnReturn.Value;
        }

        if (!string.IsNullOrWhiteSpace(ConditionNote) &&
            Enum.TryParse<ReturnCondition>(ConditionNote.Trim(), ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        return ReturnCondition.GOOD;
    }

    public string? ResolveNotes() =>
        !string.IsNullOrWhiteSpace(Notes) ? Notes.Trim()
        : !string.IsNullOrWhiteSpace(ConditionNote) ? ConditionNote.Trim()
        : null;
}

public class ReturnResponse
{
    public long ReturnId { get; set; }
    public long LoanId { get; set; }
    public CopySummary Copy { get; set; } = null!;
    public string CopyStatus => Copy?.Status.ToString() ?? string.Empty;
    public DateTime ReturnDate { get; set; }
    public ReturnCondition ConditionOnReturn { get; set; }
    public int DaysOverdue { get; set; }
    public int DurationDays { get; set; }
    public PenaltyResponse? Penalty { get; set; }
    public long? PenaltyId => Penalty?.PenaltyId;
    public decimal PenaltyAmount => Penalty?.Amount ?? 0m;
    public string Message { get; set; } = "Loan returned successfully.";
    public TriggeredReservationSummary? ReservationTriggered { get; set; }
    public UserSummary ReceivedBy { get; set; } = null!;
    public string? Notes { get; set; }
}

public class TriggeredReservationSummary
{
    public long ReservationId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public DateTime HoldExpiresAt { get; set; }
}

