using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Protocolai.Api.Http;
using Protocolai.Application.Complaints;

namespace Protocolai.Api.Controllers;

[Authorize]
[Route("api/v1/deadlines")]
public sealed class DeadlinesController(ComplaintQueries queries) : ApiControllerBase
{
    /// <summary>Agenda de prazos vencidos ou a vencer, para lembretes no app.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UpcomingDeadlineResponse>>> ListUpcoming(
        [FromQuery] UpcomingDeadlinesRequest request, CancellationToken cancellationToken) =>
        Ok(await queries.ListUpcomingDeadlinesAsync(UserId, request, cancellationToken));
}