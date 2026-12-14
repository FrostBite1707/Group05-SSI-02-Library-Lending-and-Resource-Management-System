using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("authors")]
public class Author
{
    [Key]
    [Column("author_id")]
    public long AuthorId { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    [Column("biography")]
    public string? Biography { get; set; }

    [Range(1000, 2100)]
    [Column("birth_year")]
    public short? BirthYear { get; set; }

    public ICollection<BookAuthor> BookAuthors { get; set; } = new List<BookAuthor>();
}

