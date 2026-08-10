using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using project_management_system.Data;
using project_management_system.Services;

namespace project_management_system.Tests.Infrastructure;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public static readonly string JwtKey = "test-secret-key-that-is-at-least-32-characters-long!!";
    public static readonly string JwtIssuer = "test-issuer";
    public static readonly string JwtAudience = "test-audience";

    // Shared InMemory EF internal service provider — avoids multi-provider conflict
    private static readonly IServiceProvider InMemoryEfServiceProvider =
        new ServiceCollection()
            .AddEntityFrameworkInMemoryDatabase()
            .BuildServiceProvider();

    private readonly string _dbName = Guid.NewGuid().ToString();

    /// <summary>Per-factory upload directory so tests never touch the repo or each other.</summary>
    private readonly string _uploadRoot =
        Path.Combine(Path.GetTempPath(), "pms-tests", Guid.NewGuid().ToString("N"));

    /// <summary>Singleton spy — lets tests assert on sent emails.</summary>
    public SpyEmailSender EmailSpy { get; } = new SpyEmailSender();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = JwtKey,
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=test_placeholder",
                ["FileStorage:RootPath"] = _uploadRoot
            });
        });

        builder.ConfigureServices(services =>
        {
            // Remove ALL AppDbContext-related registrations
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<AppDbContext>();

            // Register InMemory with isolated EF service provider to prevent Npgsql conflict
            services.AddDbContext<AppDbContext>(options =>
                options
                    .UseInMemoryDatabase(_dbName)
                    .UseInternalServiceProvider(InMemoryEfServiceProvider));

            // Replace email sender with singleton spy — tests assert on EmailSpy.SentEmails
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(EmailSpy);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_uploadRoot))
        {
            try { Directory.Delete(_uploadRoot, recursive: true); } catch (IOException) { }
        }
    }
}
