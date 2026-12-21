using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;

namespace LibrarySupport.Data;

/// <summary>
/// 요청마다 새 연결을 엽니다 (ODP.NET 연결 풀 사용).
/// 기존 Repository처럼 생성자에서 연결을 열어 계속 붙잡고 있지 않습니다.
/// </summary>
public sealed class OracleConnectionFactory
{
    public const string ConnectionStringName = "OracleDb";

    private readonly string _connectionString;

    public OracleConnectionFactory(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _connectionString = configuration.GetConnectionString(ConnectionStringName) ?? string.Empty;
    }

    public async Task<OracleConnection> OpenAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException(
                $"연결 문자열 '{ConnectionStringName}'이(가) 설정되지 않았습니다. " +
                "appsettings.Local.json, 사용자 비밀(user-secrets) 또는 환경 변수 " +
                $"ConnectionStrings__{ConnectionStringName} 중 하나로 설정하세요.");
        }

        var connection = new OracleConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
