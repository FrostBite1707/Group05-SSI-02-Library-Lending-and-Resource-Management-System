using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("membership_types")]
public class MembershipType
{
    [Key]
    [Column("membership_type_id")]
    public short MembershipTypeId { get; set; }

    [Required]
    [MaxLength(50)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Range(1, short.MaxValue)]
    [Column("max_active_loans")]
    public short MaxActiveLoans { get; set; }

    [Range(1, short.MaxValue)]
    [Column("loan_days")]
    public short LoanDays { get; set; }

    [Range(0, short.MaxValue)]
    [Column("max_renewals")]
    public short MaxRenewals { get; set; } = 2;

    [Range(1, short.MaxValue)]
    [Column("renewal_days")]
    public short RenewalDays { get; set; }

    [Column("max_reservations")]
    public short MaxReservations { get; set; } = 3;

    [Range(0, double.MaxValue)]
    [Column("fine_per_day", TypeName = "decimal(8,2)")]
    public decimal FinePerDay { get; set; }

    [Column("max_fine_per_loan", TypeName = "decimal(10,2)")]
    public decimal? MaxFinePerLoan { get; set; }

    [Column("annual_fee", TypeName = "decimal(10,2)")]
    public decimal AnnualFee { get; set; } = 0m;

    [Column("block_threshold", TypeName = "decimal(10,2)")]
    public decimal? BlockThreshold { get; set; }

    public ICollection<Membership> Memberships { get; set; } = new List<Membership>();
}

