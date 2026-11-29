using galaxy_api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace galaxy_api.Tests.Infrastructure;

// เปิดแอปจริงในหน่วยความจำ ต่อกับฐาน PostgreSQL สำหรับ test เท่านั้น (galaxy_test)
// ใช้ร่วมกันทุก test ใน collection "api" และล้างข้อมูลก่อนแต่ละ test
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _connectionString = BuildTestConnectionString();

    // connection string ของ test:
    // 1. ใช้ environment variable GALAXY_TEST_CONNECTION ถ้ามี
    // 2. ถ้าไม่มี ใช้ของ galaxy_dev ใน user secrets แล้วเปลี่ยนชื่อฐานเป็น galaxy_test
    private static string BuildTestConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("GALAXY_TEST_CONNECTION");

        var connectionString = fromEnv ?? new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .Build()
            .GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "No connection string. Set GALAXY_TEST_CONNECTION or ConnectionStrings:Default in user secrets.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (fromEnv is null)
        {
            builder.Database = "galaxy_test";
        }

        // ป้องกันการล้างข้อมูลผิดฐาน: test จะลบข้อมูลทุกตาราง
        if (builder.Database is null || !builder.Database.EndsWith("_test", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Refusing to run tests against database '{builder.Database}'. The name must end with '_test'.");
        }

        return builder.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
    }

    // ครั้งแรก: สร้างฐาน galaxy_test ถ้ายังไม่มี และใส่ migration ล่าสุด
    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    // ล้างข้อมูลทุกตาราง (ยกเว้นประวัติ migration)
    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var tables = await db.Database
            .SqlQueryRaw<string>(
                """
                SELECT format('%I', tablename) AS "Value"
                FROM pg_tables
                WHERE schemaname = 'public' AND tablename <> '__EFMigrationsHistory'
                """)
            .ToListAsync();

        if (tables.Count > 0)
        {
#pragma warning disable EF1002 // ชื่อตารางมาจาก pg_tables ไม่ได้มาจากผู้ใช้
            await db.Database.ExecuteSqlRawAsync(
                $"TRUNCATE TABLE {string.Join(", ", tables)} RESTART IDENTITY CASCADE");
#pragma warning restore EF1002
        }
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}

// test ที่ใช้ฐานข้อมูลอยู่ใน collection เดียวกัน จึงรันทีละ test ไม่ชนกัน
[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFactory>;
