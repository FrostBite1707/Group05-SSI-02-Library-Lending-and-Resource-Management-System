using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("loans")]
public class Loan
{
    [Key]
    [Column("loan_id")]
    public long LoanId { get; set; }

    [Column("reader_id")]
    public long ReaderId { get; set; }

    [Column("copy_id")]
    public long CopyId { get; set; }

    [Column("membership_id")]
    public long MembershipId { get; set; }

    [Column("reservation_id")]
    public long? ReservationId { get; set; }

    [Column("loan_date")]
    public DateTime LoanDate { get; set; } = DateTime.UtcNow;

    [Column("due_date")]
    public DateOnly DueDate { get; set; }

    [Range(0, short.MaxValue)]
    [Column("renewal_count")]
    public short RenewalCount { get; set; } = 0;

    [Required]
    [Column("status", TypeName = "varchar(10)")]
    public LoanStatus Status { get; set; } = LoanStatus.ACTIVE;

    [Column("issued_by")]
    public long IssuedBy { get; set; }

    [NotMapped]
    public bool IsOverdue => Status == LoanStatus.ACTIVE && DueDate < DateOnly.FromDateTime(DateTime.UtcNow);

    [ForeignKey(nameof(ReaderId))]
    public Reader Reader { get; set; } = null!;

    [ForeignKey(nameof(CopyId))]
    public Copy Copy { get; set; } = null!;

    [ForeignKey(nameof(MembershipId))]
    public Membership Membership { get; set; } = null!;

    [ForeignKey(nameof(ReservationId))]
    public Reservation? Reservation { get; set; }

    [ForeignKey(nameof(IssuedBy))]
    public User IssuedByUser { get; set; } = null!;

    public Return? Return { get; set; }
    public ICollection<Renewal> Renewals { get; set; } = new List<Renewal>();
    public ICollection<Penalty> Penalties { get; set; } = new List<Penalty>();
    public ICollection<LoanStatusHistory> StatusHistory { get; set; } = new List<LoanStatusHistory>();
}

