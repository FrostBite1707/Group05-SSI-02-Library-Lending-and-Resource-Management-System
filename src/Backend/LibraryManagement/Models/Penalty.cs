using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("penalties")]
public class Penalty
{
    [Key]
    [Column("penalty_id")]
    public long PenaltyId { get; set; }

    [Column("loan_id")]
    public long LoanId { get; set; }

    [Column("reader_id")]
    public long ReaderId { get; set; }

    [Required]
    [Column("penalty_type", TypeName = "varchar(10)")]
    public PenaltyType PenaltyType { get; set; }

    [Range(0, int.MaxValue)]
    [Column("days_overdue")]
    public int? DaysOverdue { get; set; }

    [Column("rate_applied", TypeName = "decimal(8,2)")]
    public decimal? RateApplied { get; set; }

    [Range(0, double.MaxValue)]
    [Column("amount", TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    [Range(0, double.MaxValue)]
    [Column("amount_paid", TypeName = "decimal(10,2)")]
    public decimal AmountPaid { get; set; } = 0m;

    [Required]
    [Column("status", TypeName = "varchar(15)")]
    public PenaltyStatus Status { get; set; } = PenaltyStatus.UNPAID;

    [Column("calculated_at")]
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;

    [Column("waived_by")]
    public long? WaivedBy { get; set; }

    [Column("waived_at")]
    public DateTime? WaivedAt { get; set; }

    [MaxLength(255)]
    [Column("waive_reason")]
    public string? WaiveReason { get; set; }

    [ForeignKey(nameof(LoanId))]
    public Loan Loan { get; set; } = null!;

    [ForeignKey(nameof(ReaderId))]
    public Reader Reader { get; set; } = null!;

    [ForeignKey(nameof(WaivedBy))]
    public User? WaivedByUser { get; set; }

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

