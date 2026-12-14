using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models;

namespace LibraryManagement.DTOs;

public class ReturnLoanRequest
{
    public long? LoanId { get; set; }

    [RegularExpression(@"^[A-Z0-9-]{4,30}$")]
    public string? CopyCode { get; set; }

    [Required]
    public ReturnCondition ConditionOnReturn { get; set; }

    [MaxLength(255)]
    public string? Notes { get; set; }
}

public class ReturnResponse
{
    public long ReturnId { get; set; }
    public long LoanId { get; set; }
    public CopySummary Copy { get; set; } = null!;
    public DateTime ReturnDate { get; set; }
    public ReturnCondition ConditionOnReturn { get; set; }
    public int DaysOverdue { get; set; }
    public int DurationDays { get; set; }
    public PenaltyResponse? Penalty { get; set; }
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

