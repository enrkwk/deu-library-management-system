namespace LibrarySupport.Core.Models;

/// <summary>도서 (Books 테이블).</summary>
public sealed class Book
{
    public required string BookIsbn { get; init; }
    public string? BookTitle { get; init; }
    public string? BookAuthor { get; init; }
    /// <summary>출판사.</summary>
    public string? BookPbl { get; init; }
    public int BookPrice { get; init; }
    public string? BookLink { get; init; }
    public string? BookImg { get; init; }
    public string? BookExplain { get; init; }
}
