using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("readers")]
public class Reader
{
    [Key]
    [Column("reader_id")]
    public long ReaderId { get; set; }

    [Column("user_id")]
    public long? UserId { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("card_number")]
    public string CardNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    [Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    [EmailAddress]
    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20)]
    [Column("phone")]
    public string? Phone { get; set; }

    [MaxLength(255)]
    [Column("address")]
    public string? Address { get; set; }

    [Column("date_of_birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Required]
    [Column("status", TypeName = "varchar(10)")]
    public ReaderStatus Status { get; set; } = ReaderStatus.ACTIVE;

    [Column("registered_at")]
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    [Column("registered_by")]
    public long? RegisteredBy { get; set; }

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    [ForeignKey(nameof(RegisteredBy))]
    public User? RegisteredByUser { get; set; }

    public ICollection<Membership> Memberships { get; set; } = new List<Membership>();
    public ICollection<Loan> Loans { get; set; } = new List<Loan>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<Penalty> Penalties { get; set; } = new List<Penalty>();
}

