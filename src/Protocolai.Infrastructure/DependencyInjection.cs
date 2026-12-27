using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Protocolai.Application.Abstractions;
using Protocolai.Application.Dossiers;
using Protocolai.Application.Extractions;
using Protocolai.Infrastructure.Dossiers;
using Protocolai.Infrastructure.Extraction;
using Protocolai.Infrastructure.Persistence;
using Protocolai.Infrastructure.Security;
using Protocolai.Infrastructure.Storage;

namespace Protocolai.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registra persistência e segurança a partir da configuração.</summary>
    /// <example><c>builder.Services.AddInfrastructure(builder.Configuration);</c></example>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        AddPersistence(services);
        AddSecurity(services, configuration);
        AddFiles(services, configuration);
        AddPrintExtraction(services, configuration);
        return services;
    }

    private static void AddPersistence(IServiceCollection services)
    {
        services.AddDbContext<ProtocolaiDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<IConfiguration>().GetConnectionString("Database")
                ?? throw new InvalidOperationException("Configure ConnectionStrings:Database com a conexão do PostgreSQL.")));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ProtocolaiDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IComplaintRepository, ComplaintRepository>();
    }

    private static void AddFiles(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<EvidenceStorageOptions>()
            .Bind(configuration.GetSection(EvidenceStorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IEvidenceStorage, DiskEvidenceStorage>();
        services.AddSingleton<IDossierRenderer, PdfDossierRenderer>();
    }

    private static void AddPrintExtraction(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PrintExtractionOptions>(configuration.GetSection(PrintExtractionOptions.SectionName));
        services.AddHttpClient<IPrintExtractor, ClaudePrintExtractor>(client => client.Timeout = TimeSpan.FromSeconds(60));
    }

    private static void AddSecurity(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<IOpaqueTokenGenerator, OpaqueTokenGenerator>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<IConfigureOptions<JwtBearerOptions>, JwtBearerSetup>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddAuthorization();
    }
}