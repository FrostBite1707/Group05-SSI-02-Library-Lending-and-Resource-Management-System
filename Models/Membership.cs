using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("memberships")]
public class Membership
{
    [Key]
    [Column("membership_id")]
    public long MembershipId { get; set; }

    [Column("reader_id")]
    public long ReaderId { get; set; }

    [Column("membership_type_id")]
    public short MembershipTypeId { get; set; }

    [Column("start_date")]
    public DateOnly StartDate { get; set; }

    [Column("end_date")]
    public DateOnly EndDate { get; set; }

    [Required]
    [Column("status", TypeName = "varchar(10)")]
    public MembershipStatus Status { get; set; }

    [Column("fee_paid", TypeName = "decimal(10,2)")]
    public decimal FeePaid { get; set; } = 0m;

    [ForeignKey(nameof(ReaderId))]
    public Reader Reader { get; set; } = null!;

    [ForeignKey(nameof(MembershipTypeId))]
    public MembershipType MembershipType { get; set; } = null!;

    public ICollection<Loan> Loans { get; set; } = new List<Loan>();
}

