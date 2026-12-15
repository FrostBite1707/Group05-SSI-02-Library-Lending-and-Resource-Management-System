using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("users")]
public class User
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("user_id")]
    public long UserId { get; set; }

    [Column("role_id")]
    public short RoleId { get; set; }

    [Required]
    [MaxLength(50)]
    [Column("username")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    [Column("password_hash")]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    [Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    [EmailAddress]
    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("last_login_at")]
    public DateTime? LastLoginAt { get; set; }

    [ForeignKey(nameof(RoleId))]
    public Role Role { get; set; } = null!;

    public Reader? Reader { get; set; }
    public ICollection<Reader> RegisteredReaders { get; set; } = new List<Reader>();
    public ICollection<Book> CreatedBooks { get; set; } = new List<Book>();
    public ICollection<Loan> IssuedLoans { get; set; } = new List<Loan>();
    public ICollection<Return> ReceivedReturns { get; set; } = new List<Return>();
    public ICollection<Renewal> ProcessedRenewals { get; set; } = new List<Renewal>();
    public ICollection<Penalty> WaivedPenalties { get; set; } = new List<Penalty>();
    public ICollection<Payment> ReceivedPayments { get; set; } = new List<Payment>();
}
