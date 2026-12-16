using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("books")]
public class Book
{
    [Key]
    [Column("book_id")]
    public long BookId { get; set; }

    [Required]
    [StringLength(13, MinimumLength = 13)]
    [RegularExpression(@"^[0-9]{13}$")]
    [Column("isbn", TypeName = "char(13)")]
    public string Isbn { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(255)]
    [Column("subtitle")]
    public string? Subtitle { get; set; }

    [Column("publisher_id")]
    public long PublisherId { get; set; }

    [Column("category_id")]
    public long CategoryId { get; set; }

    [Range(1000, 2100)]
    [Column("publication_year")]
    public short PublicationYear { get; set; }

    [MaxLength(30)]
    [Column("edition")]
    public string? Edition { get; set; }

    [Required]
    [StringLength(2, MinimumLength = 2)]
    [Column("language", TypeName = "char(2)")]
    public string Language { get; set; } = "en";

    [Range(1, int.MaxValue)]
    [Column("page_count")]
    public int? PageCount { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("created_by")]
    public long CreatedBy { get; set; }

    [ForeignKey(nameof(PublisherId))]
    public Publisher Publisher { get; set; } = null!;

    [ForeignKey(nameof(CategoryId))]
    public Category Category { get; set; } = null!;

    [ForeignKey(nameof(CreatedBy))]
    public User CreatedByUser { get; set; } = null!;

    public ICollection<BookAuthor> BookAuthors { get; set; } = new List<BookAuthor>();
    public ICollection<Copy> Copies { get; set; } = new List<Copy>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
