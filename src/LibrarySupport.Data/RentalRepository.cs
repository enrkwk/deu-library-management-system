using Dapper;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;

namespace LibrarySupport.Data;

internal sealed class RentalRepository(OracleConnectionFactory connectionFactory) : IRentalRepository
{
    private const string DetailSelect = """
        SELECT r.Rental_Seq, r.Book_ISBN, b.Book_Title, r.User_Phone, u.User_Name,
               r.Rental_Status, r.Rental_Date, r.Rental_Return_Date
        FROM Rentals r
        LEFT JOIN Books b ON b.Book_ISBN = r.Book_ISBN
        LEFT JOIN Users u ON u.User_Phone = r.User_Phone
        """;

    public async Task<bool> CreateAsync(Rental rental, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO Rentals
                (Rental_Seq, Book_ISBN, User_Phone, Rental_Status, Rental_Date, Rental_Return_Date)
            VALUES
                (:RentalSeq, :BookIsbn, :UserPhone, :RentalStatus, :RentalDate, :RentalReturnDate)
            """;
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await conn.ExecuteAsync(new CommandDefinition(sql, rental, cancellationToken: cancellationToken))
            .ConfigureAwait(false) > 0;
    }

    public async Task<bool> RentAsync(string isbn, string userPhone, DateTime rentalDate, DateTime dueDate,
        CancellationToken cancellationToken = default)
    {
        // 일련번호는 MAX+1, 같은 도서가 대여 중이면 아무 행도 넣지 않습니다 (한 문장이라 중복 대여를 막음).
        const string sql = """
            INSERT INTO Rentals
                (Rental_Seq, Book_ISBN, User_Phone, Rental_Status, Rental_Date, Rental_Return_Date)
            SELECT s.next_seq, :isbn, :userPhone, :rented, :rentalDate, :dueDate
            FROM (SELECT NVL(MAX(Rental_Seq), 0) + 1 AS next_seq FROM Rentals) s
            WHERE NOT EXISTS (
                SELECT 1 FROM Rentals r WHERE r.Book_ISBN = :isbn AND r.Rental_Status = :rented)
            """;
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        var args = new { isbn, userPhone, rented = RentalStatus.Rented, rentalDate, dueDate };
        return await conn.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: cancellationToken))
            .ConfigureAwait(false) > 0;
    }

    public async Task<IReadOnlyList<RentalDetail>> GetActiveAsync(string? keyword = null,
        CancellationToken cancellationToken = default)
    {
        const string sql = $"""
            {DetailSelect}
            WHERE r.Rental_Status = :rented
              AND (:kw IS NULL
                   OR UPPER(u.User_Name) LIKE '%' || UPPER(:kw) || '%'
                   OR r.User_Phone LIKE '%' || :kw || '%'
                   OR UPPER(b.Book_Title) LIKE '%' || UPPER(:kw) || '%'
                   OR r.Book_ISBN LIKE '%' || :kw || '%')
            ORDER BY r.Rental_Return_Date
            """;
        var kw = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await conn.QueryAsync<RentalDetail>(new CommandDefinition(
            sql, new { kw, rented = RentalStatus.Rented }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<IReadOnlyList<RentalDetail>> GetActiveByUserAsync(string userPhone,
        CancellationToken cancellationToken = default)
    {
        const string sql = $"""
            {DetailSelect}
            WHERE r.Rental_Status = :rented AND r.User_Phone = :userPhone
            ORDER BY r.Rental_Return_Date
            """;
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await conn.QueryAsync<RentalDetail>(new CommandDefinition(
            sql, new { userPhone, rented = RentalStatus.Rented }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<bool> ReturnAsync(int rentalSeq, DateTime returnDate, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE Rentals SET Rental_Status = :returned, Rental_Return_Date = :returnDate
            WHERE Rental_Seq = :rentalSeq AND Rental_Status = :rented
            """;
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        var args = new { rentalSeq, returnDate, returned = RentalStatus.Returned, rented = RentalStatus.Rented };
        return await conn.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: cancellationToken))
            .ConfigureAwait(false) > 0;
    }
}
