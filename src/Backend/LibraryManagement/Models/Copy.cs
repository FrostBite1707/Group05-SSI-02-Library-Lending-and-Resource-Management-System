using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("copies")]
public class Copy
{
    [Key]
    [Column("copy_id")]
    public long CopyId { get; set; }

    [Column("book_id")]
    public long BookId { get; set; }

    [Required]
    [StringLength(30, MinimumLength = 4)]
    [RegularExpression(@"^[A-Z0-9-]{4,30}$")]
    [Column("copy_code")]
    public string CopyCode { get; set; } = string.Empty;

    [Required]
    [Column("status", TypeName = "varchar(15)")]
    public CopyStatus Status { get; set; } = CopyStatus.AVAILABLE;

    [MaxLength(255)]
    [Column("condition_note")]
    public string? ConditionNote { get; set; }

    [MaxLength(50)]
    [Column("shelf_location")]
    public string? ShelfLocation { get; set; }

    [Column("acquired_date")]
    public DateOnly AcquiredDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [Range(0, double.MaxValue)]
    [Column("price", TypeName = "decimal(10,2)")]
    public decimal? Price { get; set; }

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(BookId))]
    public Book Book { get; set; } = null!;

    public ICollection<Loan> Loans { get; set; } = new List<Loan>();
    public ICollection<Reservation> AssignedReservations { get; set; } = new List<Reservation>();
}

