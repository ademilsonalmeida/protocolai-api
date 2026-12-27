using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Protocolai.Api.Http;
using Protocolai.Application.Complaints;

namespace Protocolai.Api.Controllers;

[Authorize]
[Route("api/v1/complaints/{complaintId:guid}/contacts")]
public sealed class ContactsController(ChangeComplaint changes) : ApiControllerBase
{
    /// <summary>Registra um atendimento. Reenviar o mesmo <c>id</c> devolve 200 com o já existente.</summary>
    [HttpPost]
    [ProducesResponseType<ContactResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ContactResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ContactResponse>> Add(
        Guid complaintId, AddContactRequest request, [FromServices] AddContact useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(UserId, complaintId, request, cancellationToken);
        if (result.IsFailure)
        {
            return Failure(result.Error);
        }

        var status = result.Value.WasCreated ? StatusCodes.Status201Created : StatusCodes.Status200OK;
        return StatusCode(status, result.Value.Item);
    }

    [HttpDelete("{contactId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Remove(Guid complaintId, Guid contactId, CancellationToken cancellationToken) =>
        NoContentOr(await changes.RemoveContactAsync(UserId, complaintId, contactId, cancellationToken));

    /// <summary>Registra que o consumidor pediu a gravação deste atendimento à empresa.</summary>
    [HttpPost("{contactId:guid}/recording-request")]
    public async Task<ActionResult<ComplaintResponse>> RequestRecording(
        Guid complaintId, Guid contactId, OccurrenceRequest request, CancellationToken cancellationToken) =>
        OkOr(await changes.RequestRecordingAsync(UserId, complaintId, contactId, request, cancellationToken));
}