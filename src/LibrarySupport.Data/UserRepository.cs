using Dapper;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;

namespace LibrarySupport.Data;

internal sealed class UserRepository(OracleConnectionFactory connectionFactory) : IUserRepository
{
    private const string Columns =
        "User_Phone, User_Name, User_Birthdate, User_Gender, User_Mail, User_Image, User_WithDR";

    public async Task<bool> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        const string sql = $"""
            INSERT INTO Users ({Columns})
            VALUES (:UserPhone, :UserName, :UserBirthdate, :UserGender, :UserMail, :UserImage, :UserWithDr)
            """;
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await conn.ExecuteAsync(new CommandDefinition(sql, user, cancellationToken: cancellationToken))
            .ConfigureAwait(false) > 0;
    }

    public async Task<User?> GetAsync(string userPhone, CancellationToken cancellationToken = default)
    {
        const string sql = $"SELECT {Columns} FROM Users WHERE User_Phone = :userPhone";
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await conn.QuerySingleOrDefaultAsync<User>(
            new CommandDefinition(sql, new { userPhone }, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = $"SELECT {Columns} FROM Users";
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await conn.QueryAsync<User>(
            new CommandDefinition(sql, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<IReadOnlyList<User>> SearchAsync(string? keyword, CancellationToken cancellationToken = default)
    {
        const string sql = $"""
            SELECT {Columns} FROM Users
            WHERE :kw IS NULL
               OR UPPER(User_Name) LIKE '%' || UPPER(:kw) || '%'
               OR User_Phone LIKE '%' || :kw || '%'
               OR UPPER(User_Mail) LIKE '%' || UPPER(:kw) || '%'
            ORDER BY User_Name
            """;
        var kw = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await conn.QueryAsync<User>(
            new CommandDefinition(sql, new { kw }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<bool> UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE Users SET
                User_Name = :UserName,
                User_Birthdate = :UserBirthdate,
                User_Gender = :UserGender,
                User_Mail = :UserMail,
                User_Image = :UserImage,
                User_WithDR = :UserWithDr
            WHERE User_Phone = :UserPhone
            """;
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await conn.ExecuteAsync(new CommandDefinition(sql, user, cancellationToken: cancellationToken))
            .ConfigureAwait(false) > 0;
    }

    public async Task<bool> DeleteAsync(string userPhone, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM Users WHERE User_Phone = :userPhone";
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await conn.ExecuteAsync(new CommandDefinition(sql, new { userPhone }, cancellationToken: cancellationToken))
            .ConfigureAwait(false) > 0;
    }
}
