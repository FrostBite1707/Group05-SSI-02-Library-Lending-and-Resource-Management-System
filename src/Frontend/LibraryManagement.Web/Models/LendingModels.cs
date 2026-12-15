namespace LibraryManagement.Web.Models;

public class LoanDto
{
    public int Id { get; set; }
    public int ReaderId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public int CopyId { get; set; }
    public string CopyCode { get; set; } = string.Empty;
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public DateTime LoanDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int RenewalCount { get; set; }
}

public class LoanStatusHistoryDto
{
    public int Id { get; set; }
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
    public int? PenaltyId { get; set; }
    public decimal PenaltyAmount { get; set; }
}

public class ReservationDto
{
    public int Id { get; set; }
    public int ReaderId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public int? ReservedCopyId { get; set; }
    public DateTime ReservedAt { get; set; }
    public int QueuePosition { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? HoldExpiresAt { get; set; }
}

public class PenaltyDto
{
    public int Id { get; set; }
    public int LoanId { get; set; }
    public int ReaderId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? WaiveReason { get; set; }
    public DateTime CreatedAt { get; set; }
}
