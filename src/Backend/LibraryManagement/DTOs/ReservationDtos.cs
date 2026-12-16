using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models;

namespace LibraryManagement.DTOs;

public class CreateReservationRequest
{
    [Required]
    [Range(1, long.MaxValue)]
    public long BookId { get; set; }

    public long? ReaderId { get; set; }
}

public class CancelReservationRequest
{
    [MaxLength(255)]
    public string? Reason { get; set; }
}

public class ReservationSearchRequest : PagedRequest
{
    public long? ReaderId { get; set; }
    public long? BookId { get; set; }
    public ReservationStatus? Status { get; set; }
}

public class ReservationResponse
{
    public long ReservationId { get; set; }
    public long Id => ReservationId;
    public long ReaderId => Reader?.ReaderId ?? 0;
    public string ReaderName => Reader?.FullName ?? string.Empty;
    public long BookId => Book?.BookId ?? 0;
    public string BookTitle => Book?.Title ?? string.Empty;
    public long? ReservedCopyId => AssignedCopy?.CopyId;
    public ReaderSummary Reader { get; set; } = null!;
    public BookSummary Book { get; set; } = null!;
    public DateTime ReservedAt { get; set; }
    public int? QueuePosition { get; set; }
    public ReservationStatus Status { get; set; }
    public CopySummary? AssignedCopy { get; set; }
    public DateTime? ReadyAt { get; set; }
    public DateTime? HoldExpiresAt { get; set; }
    public DateOnly? EstimatedAvailableDate { get; set; }
    public string? CancelledReason { get; set; }
}

