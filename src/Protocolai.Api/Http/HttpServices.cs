using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;

namespace Protocolai.Api.Http;

internal static class HttpServices
{
    private static readonly string[] InvalidValueMessage = ["Valor ausente ou em formato inválido."];

    public static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        services
            .AddControllers(options =>
            {
                options.Filters.Add<RequestValidationFilter>();
                options.OutputFormatters.RemoveType<StringOutputFormatter>();

                // Campos obrigatórios são regra dos validadores, que respondem em português.
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            })
            .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = InvalidRequest)
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(
                    new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
                options.JsonSerializerOptions.Converters.Add(new OffsetRequiredDateTimeConverter());
            });
        return services;
    }

    private static BadRequestObjectResult InvalidRequest(ActionContext context)
    {
        var errors = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .ToDictionary(entry => FieldName(entry.Key), _ => InvalidValueMessage);
        return new BadRequestObjectResult(ApiProblem.Validation(errors));
    }

    private static string FieldName(string key) =>
        JsonNamingPolicy.CamelCase.ConvertName(key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key);
}