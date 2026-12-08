namespace QTKD.IntegrationTests;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QTKD.Api.Data;

/// <summary>
/// WebApplicationFactory sử dụng database kiểm thử riêng biệt (InMemory),
/// tuyệt đối không đụng vào database qtkd_dev thật.
/// </summary>
public class QtkdWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"QtkdTestDb_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Gỡ bỏ cấu hình Npgsql mặc định để thay bằng InMemoryDatabase riêng cho từng test class
            services.RemoveAll<DbContextOptions<QtkdDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<QtkdDbContext>>();
            services.RemoveAll<QtkdDbContext>();

            services.AddDbContext<QtkdDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));

            using var scope = services.BuildServiceProvider().CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
            db.Database.EnsureCreated();
        });
    }
}
