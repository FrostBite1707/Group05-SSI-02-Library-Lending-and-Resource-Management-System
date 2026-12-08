using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("renewals")]
public class Renewal
{
    [Key]
    [Column("renewal_id")]
    public long RenewalId { get; set; }

    [Column("loan_id")]
    public long LoanId { get; set; }

    [Column("renewed_at")]
    public DateTime RenewedAt { get; set; } = DateTime.UtcNow;

    [Column("previous_due_date")]
    public DateOnly PreviousDueDate { get; set; }

    [Column("new_due_date")]
    public DateOnly NewDueDate { get; set; }

    [Column("renewal_number")]
    public short RenewalNumber { get; set; }

    [Column("processed_by")]
    public long ProcessedBy { get; set; }

    [ForeignKey(nameof(LoanId))]
    public Loan Loan { get; set; } = null!;

    [ForeignKey(nameof(ProcessedBy))]
    public User ProcessedByUser { get; set; } = null!;
}

