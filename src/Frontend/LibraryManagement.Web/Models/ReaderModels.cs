using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Web.Models;

public class ReaderDto
{
    public int Id { get; set; }
    public string ReaderCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? MembershipTier { get; set; }
    public string? MembershipStatus { get; set; }
    public DateTime? MembershipExpiryDate { get; set; }
    public int? MaxBorrowLimit { get; set; }
}

public class ReaderDetailDto : ReaderDto
{
    public List<MembershipDto> Memberships { get; set; } = new();
    public List<LoanDto> Loans { get; set; } = new();
    public List<PenaltyDto> Penalties { get; set; } = new();
}

public class MembershipDto
{
    public int Id { get; set; }
    public string Tier { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public int MaxBorrowLimit { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class ReaderUpsertModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Reader code is required.")]
    [MaxLength(30)]
    public string ReaderCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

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
