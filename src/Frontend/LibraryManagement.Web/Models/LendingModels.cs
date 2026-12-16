namespace LibraryManagement.Web.Models;

public class LoanDto
{
    public long Id { get; set; }
    public long LoanId { get => Id; set { if (value > 0) Id = value; } }

    public long ReaderId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public long CopyId { get; set; }
    public string CopyCode { get; set; } = string.Empty;
    public long BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public DateTime LoanDate { get; set; }
    public DateTime DueDate { get; set; }

    public DateTime? ReturnDate { get; set; }
    public DateTime? ReturnedAt
    {
        get => ReturnDate;
        set { if (value.HasValue) ReturnDate = value; }
    }

    public string Status { get; set; } = string.Empty;
    public int RenewalCount { get; set; }
    public bool Overdue { get; set; }
    public int DaysOverdue { get; set; }
    public bool CanRenew { get; set; } = true;

    public string DisplayStatus =>
        Overdue && string.Equals(Status, "ACTIVE", StringComparison.OrdinalIgnoreCase)
            ? "OVERDUE"
            : Status;
}

public class LoanStatusHistoryDto
{
    public long Id { get; set; }
    public long HistoryId { get => Id; set { if (value > 0) Id = value; } }
    public long LoanId { get; set; }
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public string? ChangedBy { get; set; }
    public string? Note { get; set; }
}

public class LoanDetailDto : LoanDto
{
    public List<LoanStatusHistoryDto> StatusHistory { get; set; } = new();
}

public class ReturnLoanResponseDto
{
    public string Message { get; set; } = string.Empty;
    public string CopyStatus { get; set; } = string.Empty;
    public long? PenaltyId { get; set; }
    public decimal PenaltyAmount { get; set; }
}

public class ReservationDto
{
    public long Id { get; set; }
    public long ReservationId { get => Id; set { if (value > 0) Id = value; } }

    public long ReaderId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public long BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public long? ReservedCopyId { get; set; }
    public DateTime ReservedAt { get; set; }
    public int? QueuePosition { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? HoldExpiresAt { get; set; }
}

public class PenaltyDto
{
    public long Id { get; set; }
    public long PenaltyId { get => Id; set { if (value > 0) Id = value; } }

    public long LoanId { get; set; }
    public long ReaderId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal Balance { get; set; }

    public string Reason { get; set; } = string.Empty;
    public string? PenaltyType
    {
        get => Reason;
        set { if (string.IsNullOrWhiteSpace(Reason) && !string.IsNullOrWhiteSpace(value)) Reason = value; }
    }

    public string Status { get; set; } = string.Empty;
    public string? WaiveReason { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime CalculatedAt
    {
        get => CreatedAt;
        set { if (CreatedAt == default && value != default) CreatedAt = value; }
    }

    public decimal RemainingAmount => Balance > 0 ? Balance : Math.Max(0, Amount - AmountPaid);
}
