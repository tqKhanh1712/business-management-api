namespace QTKD.IntegrationTests;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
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
            // Gỡ bỏ cấu hình Npgsql mặc định để thay bằng InMemoryDatabase riêng
            services.RemoveAll<DbContextOptions<QtkdDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<QtkdDbContext>>();
            services.RemoveAll<QtkdDbContext>();

            services.AddDbContext<QtkdDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Khởi tạo schema & seed data trên chính ServiceProvider của host (tránh ASP0000 BuildServiceProvider)
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        db.Database.EnsureCreated();

        return host;
    }
}
