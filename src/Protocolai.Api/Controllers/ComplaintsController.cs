using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Protocolai.Api.Http;
using Protocolai.Application.Abstractions;
using Protocolai.Application.Complaints;
using Protocolai.Application.Dossiers;

namespace Protocolai.Api.Controllers;

[Authorize]
[Route("api/v1/complaints")]
public sealed class ComplaintsController(ComplaintQueries queries, ChangeComplaint changes) : ApiControllerBase
{
    /// <summary>Abre uma reclamação. Reenviar o mesmo <c>id</c> devolve 200 com a já existente.</summary>
    [HttpPost]
    [ProducesResponseType<ComplaintResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ComplaintResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ComplaintResponse>> Open(
        OpenComplaintRequest request, [FromServices] OpenComplaint useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(UserId, request, cancellationToken);
        if (result.IsFailure)
        {
            return Failure(result.Error);
        }

        var (complaint, wasCreated) = result.Value;
        return wasCreated ? CreatedAtAction(nameof(Find), new { id = complaint.Id }, complaint) : Ok(complaint);
    }

    [HttpGet]
    public async Task<ActionResult<Page<ComplaintSummaryResponse>>> List(
        [FromQuery] ListComplaintsRequest request, CancellationToken cancellationToken) =>
        Ok(await queries.ListAsync(UserId, request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ComplaintResponse>> Find(Guid id, CancellationToken cancellationToken) =>
        OkOr(await queries.FindAsync(UserId, id, cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ComplaintResponse>> Update(
        Guid id, ComplaintRequest request, CancellationToken cancellationToken) =>
        OkOr(await changes.UpdateAsync(UserId, id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Delete(
        Guid id, [FromServices] DeleteComplaint useCase, CancellationToken cancellationToken) =>
        NoContentOr(await useCase.ExecuteAsync(UserId, id, cancellationToken));

    /// <summary>Gera o PDF factual com linha do tempo, prazos e provas.</summary>
    [HttpGet("{id:guid}/dossier")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "application/pdf")]
    public async Task<ActionResult> DownloadDossier(
        Guid id, [FromServices] GenerateDossier useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(UserId, id, cancellationToken);
        return result.IsSuccess ? File(result.Value, "application/pdf", $"dossie-{id:N}.pdf") : Failure(result.Error);
    }

    [HttpPost("{id:guid}/answer")]
    public async Task<ActionResult<ComplaintResponse>> RegisterAnswer(
        Guid id, AnswerRequest request, CancellationToken cancellationToken) =>
        OkOr(await changes.RegisterAnswerAsync(UserId, id, request, cancellationToken));

    [HttpPost("{id:guid}/charge-suspension")]
    public async Task<ActionResult<ComplaintResponse>> RegisterChargeSuspension(
        Guid id, OccurrenceRequest request, CancellationToken cancellationToken) =>
        OkOr(await changes.RegisterChargeSuspensionAsync(UserId, id, request, cancellationToken));

    [HttpPost("{id:guid}/history-request")]
    public async Task<ActionResult<ComplaintResponse>> RequestHistory(
        Guid id, OccurrenceRequest request, CancellationToken cancellationToken) =>
        OkOr(await changes.RequestHistoryAsync(UserId, id, request, cancellationToken));

    [HttpPost("{id:guid}/history-receipt")]
    public async Task<ActionResult<ComplaintResponse>> ReceiveHistory(
        Guid id, OccurrenceRequest request, CancellationToken cancellationToken) =>
        OkOr(await changes.ReceiveHistoryAsync(UserId, id, request, cancellationToken));

    [HttpPost("{id:guid}/resolve")]
    public async Task<ActionResult<ComplaintResponse>> Resolve(Guid id, CancellationToken cancellationToken) =>
        OkOr(await changes.ResolveAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/reopen")]
    public async Task<ActionResult<ComplaintResponse>> Reopen(Guid id, CancellationToken cancellationToken) =>
        OkOr(await changes.ReopenAsync(UserId, id, cancellationToken));
}