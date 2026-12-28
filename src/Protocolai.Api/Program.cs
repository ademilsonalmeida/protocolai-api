using System.Globalization;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Protocolai.Api.Http;
using Protocolai.Application;
using Protocolai.Infrastructure;
using Protocolai.Infrastructure.Persistence;
using Scalar.AspNetCore;

ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("pt-BR");

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders().AddJsonConsole();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiControllers();
builder.Services.AddApiRateLimiting(builder.Configuration);
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions.TryAdd("code", $"HTTP_{context.ProblemDetails.Status}"));
builder.Services.AddOpenApi();
builder.Services.AddCors();
builder.Services.AddHealthChecks().AddDbContextCheck<ProtocolaiDbContext>(tags: ["ready"]);

var app = builder.Build();

app.UseNoSniff();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors(policy => policy
    .WithOrigins(app.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod());
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapControllers();
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });

if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ProtocolaiDbContext>().Database.MigrateAsync();
}

await app.RunAsync();