using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("publishers")]
public class Publisher
{
    [Key]
    [Column("publisher_id")]
    public long PublisherId { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(80)]
    [Column("country")]
    public string? Country { get; set; }

    [MaxLength(200)]
    [Url]
    [Column("website")]
    public string? Website { get; set; }

    public ICollection<Book> Books { get; set; } = new List<Book>();
}

