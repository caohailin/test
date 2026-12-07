using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Xingchi.Infrastructure.Persistence;

/// <summary>
/// 设计时工厂：供 dotnet ef migrations 使用。
/// 真实连接串来自 Api 项目的 appsettings.*.json 或环境变量，不在此处硬编码密码。
/// </summary>
public class XingchiDbContextFactory : IDesignTimeDbContextFactory<XingchiDbContext>
{
    public XingchiDbContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? Environment.GetEnvironmentVariable("XINGCHI_DB_CONNECTION")
            ?? "Host=localhost;Database=xingchi;Username=postgres;Port=5432";

        var options = new DbContextOptionsBuilder<XingchiDbContext>()
            .UseNpgsql(connectionString, b => b.MigrationsAssembly("Xingchi.Infrastructure"))
            .Options;

        return new XingchiDbContext(options);
    }
}
