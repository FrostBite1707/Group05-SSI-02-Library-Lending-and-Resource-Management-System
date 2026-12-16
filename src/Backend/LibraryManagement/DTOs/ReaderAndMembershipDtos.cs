using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models;

namespace LibraryManagement.DTOs;

public class RegisterReaderRequest : IValidatableObject
{
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(@"^[+0-9\s\-().]{7,20}$", ErrorMessage = "Phone number format is invalid.")]
    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(255)]
    public string? Address { get; set; }

    [PastDate]
    public DateOnly? DateOfBirth { get; set; }

    [MaxLength(20)]
    public string? ReaderCode { get; set; }

    [Range(1, short.MaxValue)]
    public short? MembershipTypeId { get; set; }

    [MaxLength(50)]
    public string? Tier { get; set; }

    public DateOnly? StartDate { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? FeePaid { get; set; }

    public bool CreateLoginAccount { get; set; }

    [StringLength(50, MinimumLength = 3)]
    public string? Username { get; set; }

    [PasswordComplexity]
    public string? Password { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CreateLoginAccount)
        {
            if (string.IsNullOrWhiteSpace(Username))
            {
                yield return new ValidationResult(
                    "Username is required when CreateLoginAccount is true.",
                    [nameof(Username)]);
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                yield return new ValidationResult(
                    "Password is required when CreateLoginAccount is true.",
                    [nameof(Password)]);
            }
        }
    }
}

public class UpdateReaderRequest
{
    [MaxLength(120)]
    public string? FullName { get; set; }

    [RegularExpression(@"^[+0-9\s\-().]{7,20}$", ErrorMessage = "Phone number format is invalid.")]
    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(255)]
    public string? Address { get; set; }

    [EmailAddress]
    [MaxLength(150)]
    public string? Email { get; set; }
}

public class ChangeReaderStatusRequest : IValidatableObject
{
    [Required]
    public ReaderStatus Status { get; set; }

    [Required]
    [MaxLength(255)]
    public string Reason { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status != ReaderStatus.ACTIVE &&
            Status != ReaderStatus.SUSPENDED &&
            Status != ReaderStatus.CLOSED)
        {
            yield return new ValidationResult(
                "Reader status can only be changed to ACTIVE, SUSPENDED, or CLOSED.",
                [nameof(Status)]);
        }
    }
}

public class RenewMembershipRequest
{
    [Range(1, short.MaxValue)]
    public short? MembershipTypeId { get; set; }

    [MaxLength(50)]
    public string? Tier { get; set; }

    [Range(1, 60)]
    public int? DurationMonths { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? FeePaid { get; set; }

    public DateOnly? StartDate { get; set; }
}

public class ReaderResponse
{
    public long ReaderId { get; set; }
    public long Id => ReaderId;
    public string CardNumber { get; set; } = string.Empty;
    public string ReaderCode => CardNumber;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public ReaderStatus Status { get; set; }
    public DateTime RegisteredAt { get; set; }
    public MembershipResponse? CurrentMembership { get; set; }
    public string? MembershipTier => CurrentMembership?.MembershipType;
    public string? MembershipStatus => CurrentMembership?.Status.ToString();
    public DateOnly? MembershipExpiryDate => CurrentMembership?.EndDate;
    public short? MaxBorrowLimit => CurrentMembership?.MaxActiveLoans;
    public IReadOnlyList<MembershipResponse> Memberships { get; set; } = Array.Empty<MembershipResponse>();
    public int ActiveLoanCount { get; set; }
    public int BorrowLimitRemaining { get; set; }
    public int ActiveReservationCount { get; set; }
    public decimal UnpaidPenaltyTotal { get; set; }
    public bool CanBorrow { get; set; }
    public string? BlockReason { get; set; }
}

public class MembershipResponse
{
    public long MembershipId { get; set; }
    public long Id => MembershipId;
    public string MembershipType { get; set; } = string.Empty;
    public string Tier => MembershipType;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateOnly ExpiryDate => EndDate;
    public MembershipStatus Status { get; set; }
    public decimal FeePaid { get; set; }
    public short MaxActiveLoans { get; set; }
    public short MaxBorrowLimit => MaxActiveLoans;
    public short LoanDays { get; set; }
    public short MaxRenewals { get; set; }
    public short RenewalDays { get; set; }
    public short MaxReservations { get; set; }
    public decimal FinePerDay { get; set; }
    public decimal? MaxFinePerLoan { get; set; }
}

public class MembershipTypeRequest
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [Range(1, short.MaxValue)]
    public short MaxActiveLoans { get; set; }

    [Range(1, short.MaxValue)]
    public short LoanDays { get; set; }

    [Range(0, short.MaxValue)]
    public short MaxRenewals { get; set; } = 2;

    [Range(1, short.MaxValue)]
    public short RenewalDays { get; set; }

    [Range(0, short.MaxValue)]
    public short MaxReservations { get; set; } = 3;

    [Range(0, double.MaxValue)]
    public decimal FinePerDay { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? MaxFinePerLoan { get; set; }

    [Range(0, double.MaxValue)]
    public decimal AnnualFee { get; set; } = 0m;

    [Range(0, double.MaxValue)]
    public decimal? BlockThreshold { get; set; }
}

public class MembershipTypeResponse
{
    public short MembershipTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public short MaxActiveLoans { get; set; }
    public short LoanDays { get; set; }
    public short MaxRenewals { get; set; }
    public short RenewalDays { get; set; }
    public short MaxReservations { get; set; }
    public decimal FinePerDay { get; set; }
    public decimal? MaxFinePerLoan { get; set; }
    public decimal AnnualFee { get; set; }
    public decimal? BlockThreshold { get; set; }
}

