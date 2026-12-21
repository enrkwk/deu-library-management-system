using Dapper;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Data.Demo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibrarySupport.Data;

public static class ServiceCollectionExtensions
{
    /// <summary>설정 키 Data:Provider. "Demo"면 메모리 샘플 데이터, 그 외에는 Oracle.</summary>
    public const string ProviderKey = "Data:Provider";

    public static IServiceCollection AddLibraryData(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (string.Equals(configuration[ProviderKey], "Demo", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton(new DataSourceInfo("데모 데이터", IsDemo: true));
            services.AddSingleton(sp =>
            {
                var store = new InMemoryLibraryStore();
                DemoData.Seed(store, sp.GetRequiredService<TimeProvider>().GetLocalNow().Date);
                return store;
            });
            services.AddSingleton<IBookRepository, InMemoryBookRepository>();
            services.AddSingleton<IUserRepository, InMemoryUserRepository>();
            services.AddSingleton<IRentalRepository, InMemoryRentalRepository>();
            return services;
        }

        // BOOK_ISBN 같은 컬럼을 BookIsbn 속성에 매핑합니다.
        DefaultTypeMap.MatchNamesWithUnderscores = true;

        services.AddSingleton(new DataSourceInfo("Oracle", IsDemo: false));
        services.AddSingleton<OracleConnectionFactory>();
        services.AddSingleton<OracleProcedureExecutor>();
        services.AddSingleton<IBookRepository, BookRepository>();
        services.AddSingleton<IUserRepository, UserRepository>();
        services.AddSingleton<IRentalRepository, RentalRepository>();
        return services;
    }
}
