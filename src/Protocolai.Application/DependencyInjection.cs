using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Protocolai.Application.Accounts;
using Protocolai.Application.Complaints;
using Protocolai.Application.Dossiers;
using Protocolai.Application.Evidences;
using Protocolai.Application.Extractions;

namespace Protocolai.Application;

public static class DependencyInjection
{
    /// <summary>Registra casos de uso e validadores.</summary>
    /// <example><c>builder.Services.AddApplication();</c></example>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssemblyContaining<RegisterUserValidator>();
        services.AddScoped<SessionIssuer>();
        services.AddScoped<RegisterUser>();
        services.AddScoped<Login>();
        services.AddScoped<RefreshSession>();
        services.AddScoped<Logout>();
        services.AddScoped<GetProfile>();
        services.AddScoped<DeleteAccount>();
        services.AddScoped<OpenComplaint>();
        services.AddScoped<AddContact>();
        services.AddScoped<ChangeComplaint>();
        services.AddScoped<DeleteComplaint>();
        services.AddScoped<ComplaintQueries>();
        services.AddScoped<AddEvidence>();
        services.AddScoped<ReadEvidence>();
        services.AddScoped<RemoveEvidence>();
        services.AddScoped<GenerateDossier>();
        services.AddScoped<ExtractPrint>();
        return services;
    }
}