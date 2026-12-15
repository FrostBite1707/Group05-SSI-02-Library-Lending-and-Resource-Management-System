using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models;

namespace LibraryManagement.DTOs;

public class CreateCopyRequest : IValidatableObject
{
    [Required]
    [RegularExpression(@"^[A-Z0-9-]{4,30}$")]
    public string CopyCode { get; set; } = string.Empty;

    public CopyStatus Status { get; set; } = CopyStatus.AVAILABLE;

    [MaxLength(255)]
    public string? ConditionNote { get; set; }

    [MaxLength(50)]
    public string? ShelfLocation { get; set; }

    [NotInFutureDate]
    public DateOnly? AcquiredDate { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? Price { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status != CopyStatus.AVAILABLE && Status != CopyStatus.DAMAGED)
        {
            yield return new ValidationResult(
                "Initial copy status can only be AVAILABLE or DAMAGED.",
                [nameof(Status)]);
        }
    }
}

public class UpdateCopyRequest
{
    [MaxLength(255)]
    public string? ConditionNote { get; set; }

    [MaxLength(50)]
    public string? ShelfLocation { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? Price { get; set; }
}

public class ChangeCopyStatusRequest : IValidatableObject
{
    [Required]
    public CopyStatus Status { get; set; }

    [MaxLength(255)]
    public string? Reason { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status != CopyStatus.AVAILABLE &&
            Status != CopyStatus.DAMAGED &&
            Status != CopyStatus.LOST &&
            Status != CopyStatus.WITHDRAWN)
        {
            yield return new ValidationResult(
                "Copy status can only be manually changed to AVAILABLE, DAMAGED, LOST, or WITHDRAWN.",
                [nameof(Status)]);
        }

        if ((Status == CopyStatus.LOST || Status == CopyStatus.WITHDRAWN || Status == CopyStatus.DAMAGED) &&
            string.IsNullOrWhiteSpace(Reason))
        {
            yield return new ValidationResult(
                "Reason is required when changing copy status to LOST, WITHDRAWN, or DAMAGED.",
                [nameof(Reason)]);
        }
    }
}

public class CopyResponse
{
    public long CopyId { get; set; }
    public string CopyCode { get; set; } = string.Empty;
    public CopyStatus Status { get; set; }
    public BookSummary Book { get; set; } = null!;
    public string? ConditionNote { get; set; }
    public string? ShelfLocation { get; set; }
    public DateOnly AcquiredDate { get; set; }
    public decimal? Price { get; set; }
    public DateTime UpdatedAt { get; set; }
    public CurrentLoanSummary? CurrentLoan { get; set; }
}

public class CurrentLoanSummary
{
    public long LoanId { get; set; }
    public string ReaderName { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
}

public class CopyAvailabilityResponse
{
    public long BookId { get; set; }
    public int TotalCopies { get; set; }
    public int Available { get; set; }
    public int OnLoan { get; set; }
    public int OnHold { get; set; }
    public int Damaged { get; set; }
    public int Lost { get; set; }
    public int Withdrawn { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public int QueueLength { get; set; }
}

