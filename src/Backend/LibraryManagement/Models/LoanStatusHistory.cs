using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("loan_status_history")]
public class LoanStatusHistory
{
    [Key]
    [Column("history_id")]
    public long HistoryId { get; set; }

    [Column("loan_id")]
    public long LoanId { get; set; }

    [MaxLength(20)]
    [Column("from_status", TypeName = "varchar(20)")]
    public string? FromStatus { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("to_status", TypeName = "varchar(20)")]
    public string ToStatus { get; set; } = string.Empty;

    [Column("changed_at")]
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    [Column("changed_by")]
    public long? ChangedBy { get; set; }

    [MaxLength(500)]
    [Column("note")]
    public string? Note { get; set; }

    [ForeignKey(nameof(LoanId))]
    public Loan Loan { get; set; } = null!;

    [ForeignKey(nameof(ChangedBy))]
    public User? ChangedByUser { get; set; }
}
