using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("returns")]
public class Return
{
    [Key]
    [Column("return_id")]
    public long ReturnId { get; set; }

    [Column("loan_id")]
    public long LoanId { get; set; }

    [Column("return_date")]
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;

    [Required]
    [Column("condition_on_return", TypeName = "varchar(10)")]
    public ReturnCondition ConditionOnReturn { get; set; }

    [Range(0, int.MaxValue)]
    [Column("days_overdue")]
    public int DaysOverdue { get; set; } = 0;

    [Column("received_by")]
    public long ReceivedBy { get; set; }

    [MaxLength(255)]
    [Column("notes")]
    public string? Notes { get; set; }

    [ForeignKey(nameof(LoanId))]
    public Loan Loan { get; set; } = null!;

    [ForeignKey(nameof(ReceivedBy))]
    public User ReceivedByUser { get; set; } = null!;
}

