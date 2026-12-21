using System.Data;
using Oracle.ManagedDataAccess.Client;

namespace LibrarySupport.Data;

/// <summary>
/// 저장 프로시저 호출 도우미 (기존 IFW.DATA의 OracleProcedureHelper 대체).
/// </summary>
public sealed class OracleProcedureExecutor(OracleConnectionFactory connectionFactory)
{
    /// <summary>OUT_CURSOR 이름의 REF CURSOR를 반환하는 프로시저를 호출합니다.</summary>
    public async Task<DataTable> ExecuteWithCursorAsync(
        string procedureName,
        IEnumerable<OracleParameter>? parameters = null,
        CancellationToken cancellationToken = default)
    {
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = CreateCommand(conn, procedureName, parameters);
        cmd.Parameters.Add(new OracleParameter("OUT_CURSOR", OracleDbType.RefCursor, ParameterDirection.Output));

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var table = new DataTable();
        table.Load(reader);
        return table;
    }

    /// <summary>결과 집합이 없는 프로시저를 호출하고 영향받은 행 수를 돌려줍니다.</summary>
    public async Task<int> ExecuteNonQueryAsync(
        string procedureName,
        IEnumerable<OracleParameter>? parameters = null,
        CancellationToken cancellationToken = default)
    {
        await using var conn = await connectionFactory.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = CreateCommand(conn, procedureName, parameters);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static OracleCommand CreateCommand(
        OracleConnection connection, string procedureName, IEnumerable<OracleParameter>? parameters)
    {
        var cmd = connection.CreateCommand();
        cmd.CommandText = procedureName;
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.BindByName = true;
        if (parameters is not null)
        {
            foreach (var parameter in parameters)
            {
                cmd.Parameters.Add(parameter);
            }
        }

        return cmd;
    }
}
