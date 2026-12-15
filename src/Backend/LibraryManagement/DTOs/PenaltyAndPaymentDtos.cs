using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models;

namespace LibraryManagement.DTOs;

public class CalculatePenaltiesRequest
{
    public DateOnly? AsOfDate { get; set; }
}

public class CalculatePenaltiesResponse
{
    public int Processed { get; set; }
    public int Created { get; set; }
    public int Updated { get; set; }
    public decimal TotalAmount { get; set; }
}

public class WaivePenaltyRequest
{
    [Required]
    [StringLength(255, MinimumLength = 5)]
    public string Reason { get; set; } = string.Empty;
}

public class CreatePaymentRequest
{
    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [Required]
    public PaymentMethod PaymentMethod { get; set; }

    [MaxLength(50)]
    public string? ReferenceNo { get; set; }
}

public class PenaltySearchRequest : PagedRequest
{
    public long? ReaderId { get; set; }
    public long? LoanId { get; set; }
    public PenaltyStatus? Status { get; set; }
    public PenaltyType? Type { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public class PenaltyResponse
{
    public long PenaltyId { get; set; }
    public long LoanId { get; set; }
    public ReaderSummary Reader { get; set; } = null!;
    public BookSummary Book { get; set; } = null!;
    public PenaltyType PenaltyType { get; set; }
    public int? DaysOverdue { get; set; }
    public decimal? RateApplied { get; set; }
    public decimal Amount { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal Balance { get; set; }
    public PenaltyStatus Status { get; set; }
    public DateTime CalculatedAt { get; set; }
    public UserSummary? WaivedBy { get; set; }
    public DateTime? WaivedAt { get; set; }
    public string? WaiveReason { get; set; }
    public IReadOnlyList<PaymentResponse>? Payments { get; set; }
}

public class PaymentResponse
{
    public long PaymentId { get; set; }
    public long PenaltyId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public DateTime PaymentDate { get; set; }
    public string? ReferenceNo { get; set; }
    public UserSummary ReceivedBy { get; set; } = null!;
}

public class CreatePaymentResponse : PaymentResponse
{
    public PenaltyStatus PenaltyStatus { get; set; }
    public decimal RemainingBalance { get; set; }
}

