using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models;

[Table("book_authors")]
public class BookAuthor
{
    [Column("book_id")]
    public long BookId { get; set; }

    [Column("author_id")]
    public long AuthorId { get; set; }

    [Column("author_order")]
    public short AuthorOrder { get; set; } = 1;

    [ForeignKey(nameof(BookId))]
    public Book Book { get; set; } = null!;

    [ForeignKey(nameof(AuthorId))]
    public Author Author { get; set; } = null!;
}

