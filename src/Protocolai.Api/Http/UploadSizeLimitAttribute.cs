using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Protocolai.Application.Files;

namespace Protocolai.Api.Http;

/// <summary>
/// Limita o upload antes de o corpo ser lido. Existe no lugar de <see cref="RequestSizeLimitAttribute"/>
/// porque aquele aborta a leitura do formulário e o cliente recebe um erro que não menciona o tamanho.
/// </summary>
/// <example><c>[UploadSizeLimit(10 * 1024 * 1024)]</c></example>
[AttributeUsage(AttributeTargets.Method)]
public sealed class UploadSizeLimitAttribute(long maxFileSizeInBytes) : Attribute, IResourceFilter
{
    // Espaço para os delimitadores e os campos de texto do formulário.
    private const long FormOverheadInBytes = 64 * 1024;

    public long MaxFileSizeInBytes { get; } = maxFileSizeInBytes;

    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var bodyLimit = MaxFileSizeInBytes + FormOverheadInBytes;
        if (context.HttpContext.Request.ContentLength > bodyLimit)
        {
            context.Result = new BadRequestObjectResult(ApiProblem.From(FileErrors.TooLarge(MaxFileSizeInBytes)));
            return;
        }

        // Sem Content-Length, o servidor interrompe a leitura ao atingir o limite.
        if (context.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } feature)
        {
            feature.MaxRequestBodySize = bodyLimit;
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}