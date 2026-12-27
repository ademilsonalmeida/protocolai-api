using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Protocolai.Application.Extractions;
using Protocolai.IntegrationTests.Support;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ApiFactory))]

namespace Protocolai.IntegrationTests.Support;

/// <summary>API real sobre um PostgreSQL descartável, com o relógio parado em <see cref="Now"/>.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly DateTimeOffset Now = new(2026, 12, 24, 12, 0, 0, TimeSpan.FromHours(-3));

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    /// <summary>Pasta temporária das provas, apagada ao final.</summary>
    public string EvidenceRoot { get; } = Directory.CreateTempSubdirectory("protocolai-tests-").FullName;

    /// <summary>Resposta simulada da Anthropic. Nenhum teste sai para a rede.</summary>
    internal FakeAnthropic Anthropic { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();

        // Sobe a API uma vez antes dos testes: hosts paralelos disputariam a criação do banco.
        StartServer();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
        Directory.Delete(EvidenceRoot, recursive: true);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", _database.GetConnectionString());
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(Guid.NewGuid().ToByteArray().Concat(Guid.NewGuid().ToByteArray()).ToArray()));
        builder.UseSetting("RateLimits:AuthenticationPerMinute", "100000");
        builder.UseSetting("RateLimits:ExtractionsPerMinute", "3");
        builder.UseSetting("EvidenceStorage:RootPath", EvidenceRoot);
        builder.UseSetting("PrintExtraction:ApiKey", FakeAnthropic.ApiKey);
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient(nameof(IPrintExtractor)).ConfigurePrimaryHttpMessageHandler(() => Anthropic);
            services.AddLogging(logging => logging.ClearProviders());
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FakeTimeProvider(Now)));
        });
    }
}