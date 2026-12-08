namespace QTKD.IntegrationTests;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql;
using QTKD.Api.Data;

/// <summary>
/// WebApplicationFactory sử dụng database kiểm thử PostgreSQL riêng biệt (qtkd_test),
/// tuyệt đối không đụng vào database qtkd_dev.
/// Nếu máy chạy chưa cấu hình User Secrets / biến môi trường PostgreSQL, tự động fallback sang InMemory.
/// </summary>
public class QtkdWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _inMemoryDbName = $"QtkdTestDb_{Guid.NewGuid():N}";
    private string? _postgresTestConnectionString;

    public bool UsingPostgreSql => _postgresTestConnectionString is not null;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var testConfig = new ConfigurationBuilder()
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        _postgresTestConnectionString = ResolvePostgresTestConnectionString(testConfig);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<QtkdDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<QtkdDbContext>>();
            services.RemoveAll<QtkdDbContext>();

            if (_postgresTestConnectionString is not null)
            {
                services.AddDbContext<QtkdDbContext>(options =>
                    options.UseNpgsql(_postgresTestConnectionString));
            }
            else
            {
                services.AddDbContext<QtkdDbContext>(options =>
                    options.UseInMemoryDatabase(_inMemoryDbName));
            }
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();

        if (UsingPostgreSql)
        {
            var targetDb = db.Database.GetDbConnection().Database;
            if (!string.Equals(targetDb, "qtkd_test", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Safety guard: Integration tests refuse to drop database '{targetDb}'. Only 'qtkd_test' is allowed.");
            }

            Console.WriteLine($"[QTKD.IntegrationTests] Using PostgreSQL database: {targetDb}");

            // Tạo lại database kiểm thử riêng qtkd_test sạch sẽ và chạy toàn bộ EF Core Migrations
            db.Database.EnsureDeleted();
            db.Database.Migrate();
        }
        else
        {
            Console.WriteLine($"[QTKD.IntegrationTests] Using InMemory database: {_inMemoryDbName}");
            db.Database.EnsureCreated();
        }

        return host;
    }

    private static string? ResolvePostgresTestConnectionString(IConfiguration config)
    {
        var explicitTestConn = config["QTKD_TEST_CONNECTION"];
        if (!string.IsNullOrWhiteSpace(explicitTestConn))
        {
            return explicitTestConn;
        }

        var defaultConn = config.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(defaultConn) || defaultConn.Contains("<your-password>", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var csBuilder = new NpgsqlConnectionStringBuilder(defaultConn)
        {
            Database = "qtkd_test"
        };
        return csBuilder.ConnectionString;
    }
}
