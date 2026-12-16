using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("reservations")]
public class Reservation
{
    [Key]
    [Column("reservation_id")]
    public long ReservationId { get; set; }

    [Column("reader_id")]
    public long ReaderId { get; set; }

    [Column("book_id")]
    public long BookId { get; set; }

    [Column("reserved_at")]
    public DateTime ReservedAt { get; set; } = DateTime.UtcNow;

    [Range(1, int.MaxValue)]
    [Column("queue_position")]
    public int? QueuePosition { get; set; }

    [Required]
    [Column("status", TypeName = "varchar(10)")]
    public ReservationStatus Status { get; set; } = ReservationStatus.PENDING;

    [Column("assigned_copy_id")]
    public long? AssignedCopyId { get; set; }

    [Column("ready_at")]
    public DateTime? ReadyAt { get; set; }

    [Column("hold_expires_at")]
    public DateTime? HoldExpiresAt { get; set; }

    [MaxLength(255)]
    [Column("cancelled_reason")]
    public string? CancelledReason { get; set; }

    [ForeignKey(nameof(ReaderId))]
    public Reader Reader { get; set; } = null!;

    [ForeignKey(nameof(BookId))]
    public Book Book { get; set; } = null!;

    [ForeignKey(nameof(AssignedCopyId))]
    public Copy? AssignedCopy { get; set; }

    public Loan? Loan { get; set; }
}

