using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Protocolai.Api.Http;
using Protocolai.Application.Extractions;
using Protocolai.Application.Files;

namespace Protocolai.Api.Controllers;

[Authorize]
[Route("api/v1/extractions")]
public sealed class ExtractionsController : ApiControllerBase
{
    /// <summary>
    /// Sugere os dados de um atendimento a partir de um print. A imagem é enviada à Anthropic,
    /// por isso exige <c>consent=true</c>. Nada é salvo.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [EnableRateLimiting(RateLimiting.ExtractionPolicy)]
    [UploadSizeLimit(ExtractPrint.MaxSizeInBytes)]
    public async Task<ActionResult<PrintExtraction>> Extract(
        IFormFile? file,
        [FromForm] bool consent,
        [FromServices] ExtractPrint useCase,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return Failure(FileErrors.Empty);
        }

        await using var image = file.OpenReadStream();
        return OkOr(await useCase.ExecuteAsync(image, consent, cancellationToken));
    }
}