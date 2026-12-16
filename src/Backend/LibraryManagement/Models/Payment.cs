using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("payments")]
public class Payment
{
    [Key]
    [Column("payment_id")]
    public long PaymentId { get; set; }

    [Column("penalty_id")]
    public long PenaltyId { get; set; }

    [Range(0.01, double.MaxValue)]
    [Column("amount", TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    [Required]
    [Column("payment_method", TypeName = "varchar(10)")]
    public PaymentMethod PaymentMethod { get; set; }

    [Column("payment_date")]
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

    [MaxLength(50)]
    [Column("reference_no")]
    public string? ReferenceNo { get; set; }

    [Column("received_by")]
    public long ReceivedBy { get; set; }

    [ForeignKey(nameof(PenaltyId))]
    public Penalty Penalty { get; set; } = null!;

    [ForeignKey(nameof(ReceivedBy))]
    public User ReceivedByUser { get; set; } = null!;
}

