using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Web.Models;

public class ReaderDto
{
    public long Id { get; set; }
    public long ReaderId { get => Id; set { if (value > 0) Id = value; } }

    public string ReaderCode { get; set; } = string.Empty;
    public string CardNumber
    {
        get => ReaderCode;
        set { if (!string.IsNullOrWhiteSpace(value)) ReaderCode = value; }
    }

    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Status { get; set; }
    public string? MembershipTier { get; set; }
    public string? MembershipStatus { get; set; }
    public DateTime? MembershipExpiryDate { get; set; }
    public int? MaxBorrowLimit { get; set; }
    public MembershipDto? CurrentMembership { get; set; }
    public int ActiveLoanCount { get; set; }
    public decimal UnpaidPenaltyTotal { get; set; }
    public bool CanBorrow { get; set; } = true;
    public string? BlockReason { get; set; }

    public string? EffectiveTier => !string.IsNullOrWhiteSpace(MembershipTier)
        ? MembershipTier
        : CurrentMembership?.Tier;

    public string? EffectiveMembershipStatus => !string.IsNullOrWhiteSpace(MembershipStatus)
        ? MembershipStatus
        : CurrentMembership?.Status;

    public DateTime? EffectiveExpiryDate => MembershipExpiryDate ?? CurrentMembership?.ExpiryDate;
}

public class ReaderDetailDto : ReaderDto
{
    public List<MembershipDto> Memberships { get; set; } = new();
    public List<LoanDto> Loans { get; set; } = new();
    public List<PenaltyDto> Penalties { get; set; } = new();
}

public class MembershipDto
{
    public long Id { get; set; }
    public long MembershipId { get => Id; set { if (value > 0) Id = value; } }

    public string Tier { get; set; } = string.Empty;
    public string MembershipType
    {
        get => Tier;
        set { if (!string.IsNullOrWhiteSpace(value)) Tier = value; }
    }

    public DateTime StartDate { get; set; }

    public DateTime ExpiryDate { get; set; }
    public DateTime EndDate
    {
        get => ExpiryDate;
        set { if (value != default) ExpiryDate = value; }
    }

    public int MaxBorrowLimit { get; set; }
    public int MaxActiveLoans
    {
        get => MaxBorrowLimit;
        set { if (value > 0) MaxBorrowLimit = value; }
    }

    public string Status { get; set; } = string.Empty;
}

public class ReaderUpsertModel
{
    public long? Id { get; set; }

    [MaxLength(30)]
    public string? ReaderCode { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [RegularExpression(@"^[+0-9\s\-().]{7,20}$", ErrorMessage = "Phone number format is invalid.")]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Address { get; set; }

    [Required]
    public string Tier { get; set; } = "Standard";
}

public class AddMembershipModel
{
    [Required]
    public string Tier { get; set; } = "Standard";

    [Range(1, 60)]
    public int DurationMonths { get; set; } = 12;

    [Range(1, 50)]
    public int MaxBorrowLimit { get; set; } = 5;
}

public class ReaderListViewModel
{
    public PagedResult<ReaderDto> Result { get; set; } = new();
    public string? Query { get; set; }
    public string SortBy { get; set; } = "fullName";
    public string SortDir { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? ErrorMessage { get; set; }
}
