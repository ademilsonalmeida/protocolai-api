using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Protocolai.Api.Http;
using Protocolai.Application.Complaints;
using Protocolai.Application.Evidences;
using Protocolai.Application.Files;

namespace Protocolai.Api.Controllers;

[Authorize]
[Route("api/v1/complaints/{complaintId:guid}/evidences")]
public sealed class EvidencesController : ApiControllerBase
{
    /// <summary>Anexa PNG, JPEG, WebP, PDF, MP3, M4A ou OGG de até 10 MB.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [UploadSizeLimit(AddEvidence.MaxSizeInBytes)]
    [ProducesResponseType<EvidenceResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<EvidenceResponse>> Add(
        Guid complaintId,
        IFormFile? file,
        [FromForm, StringLength(500, ErrorMessage = "A descrição aceita até 500 caracteres.")] string? description,
        [FromServices] AddEvidence useCase,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return Failure(FileErrors.Empty);
        }

        await using var content = file.OpenReadStream();
        var upload = new EvidenceUpload(file.FileName, content, description);
        var result = await useCase.ExecuteAsync(UserId, complaintId, upload, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Download), new { complaintId, evidenceId = result.Value.Id }, result.Value)
            : Failure(result.Error);
    }

    [HttpGet("{evidenceId:guid}/content")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, "application/octet-stream")]
    public async Task<ActionResult> Download(
        Guid complaintId, Guid evidenceId, [FromServices] ReadEvidence useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(UserId, complaintId, evidenceId, cancellationToken);
        if (result.IsFailure)
        {
            return Failure(result.Error);
        }

        // Impede que o navegador interprete como página um arquivo enviado por usuário.
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    [HttpDelete("{evidenceId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Remove(
        Guid complaintId, Guid evidenceId, [FromServices] RemoveEvidence useCase, CancellationToken cancellationToken) =>
        NoContentOr(await useCase.ExecuteAsync(UserId, complaintId, evidenceId, cancellationToken));
}