using Dapper;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;

namespace LibrarySupport.Data;

internal sealed class BookRepository(OracleConnectionFactory connectionFactory) : IBookRepository
{
    private const string Columns =
        "Book_ISBN, Book_Title, Book_Author, Book_Pbl, Book_Price, Book_Link, Book_Img, Book_Explain";

    public async Task<bool> CreateAsync(Book book, CancellationToken cancellationToken = default)
    {
        const string sql = $"""
            INSERT INTO Books ({Columns})
            VALUES (:BookIsbn, :BookTitle, :BookAuthor, :BookPbl, :BookPrice, :BookLink, :BookImg, :BookExplain)
            """;
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await conn.ExecuteAsync(new CommandDefinition(sql, book, cancellationToken: cancellationToken))
            .ConfigureAwait(false) > 0;
    }

    public async Task<Book?> GetAsync(string isbn, CancellationToken cancellationToken = default)
    {
        const string sql = $"SELECT {Columns} FROM Books WHERE Book_ISBN = :isbn";
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await conn.QuerySingleOrDefaultAsync<Book>(
            new CommandDefinition(sql, new { isbn }, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = $"SELECT {Columns} FROM Books";
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await conn.QueryAsync<Book>(
            new CommandDefinition(sql, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<IReadOnlyList<Book>> SearchAsync(string? keyword, CancellationToken cancellationToken = default)
    {
        const string sql = $"""
            SELECT {Columns} FROM Books
            WHERE :kw IS NULL
               OR UPPER(Book_Title) LIKE '%' || UPPER(:kw) || '%'
               OR UPPER(Book_Author) LIKE '%' || UPPER(:kw) || '%'
               OR UPPER(Book_Pbl) LIKE '%' || UPPER(:kw) || '%'
               OR Book_ISBN LIKE '%' || :kw || '%'
            ORDER BY Book_Title
            """;
        var kw = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await conn.QueryAsync<Book>(
            new CommandDefinition(sql, new { kw }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<bool> UpdateAsync(Book book, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE Books SET
                Book_Title = :BookTitle,
                Book_Author = :BookAuthor,
                Book_Pbl = :BookPbl,
                Book_Price = :BookPrice,
                Book_Link = :BookLink,
                Book_Img = :BookImg,
                Book_Explain = :BookExplain
            WHERE Book_ISBN = :BookIsbn
            """;
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await conn.ExecuteAsync(new CommandDefinition(sql, book, cancellationToken: cancellationToken))
            .ConfigureAwait(false) > 0;
    }

    public async Task<bool> DeleteAsync(string isbn, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM Books WHERE Book_ISBN = :isbn";
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await conn.ExecuteAsync(new CommandDefinition(sql, new { isbn }, cancellationToken: cancellationToken))
            .ConfigureAwait(false) > 0;
    }
}
