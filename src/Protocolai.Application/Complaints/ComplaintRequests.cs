using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Complaints;

public record ComplaintRequest(
    string CompanyName,
    CompanySector? Sector,
    ComplaintCategory? Category,
    string Subject,
    string Description,
    DateTimeOffset? RegisteredAt)
{
    internal ComplaintDetails ToDetails() => new(
        CompanyName.Trim(), Sector!.Value, Category!.Value, Subject.Trim(), Description.Trim(), RegisteredAt!.Value);
}

/// <param name="Id">Gerado pelo app para permitir o registro offline e o reenvio sem duplicar.</param>
public sealed record OpenComplaintRequest(
    Guid? Id,
    string CompanyName,
    CompanySector? Sector,
    ComplaintCategory? Category,
    string Subject,
    string Description,
    DateTimeOffset? RegisteredAt)
    : ComplaintRequest(CompanyName, Sector, Category, Subject, Description, RegisteredAt);

/// <inheritdoc cref="OpenComplaintRequest"/>
public sealed record AddContactRequest(
    Guid? Id,
    ContactChannel? Channel,
    DateTimeOffset? OccurredAt,
    string? ProtocolNumber,
    string? AttendantName,
    string? Notes)
{
    internal ContactDetails ToDetails() =>
        new(Channel!.Value, OccurredAt!.Value, Clean(ProtocolNumber), Clean(AttendantName), Clean(Notes));

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

public sealed record AnswerRequest(DateTimeOffset? AnsweredAt, string Summary);

/// <summary>Data em que um fato aconteceu: suspensão da cobrança, pedido ou recebimento.</summary>
public sealed record OccurrenceRequest(DateTimeOffset? OccurredAt);

public sealed record ListComplaintsRequest(ComplaintStatus? Status, int Page = 1, int PageSize = 20);

public sealed record UpcomingDeadlinesRequest(int WithinDays = 7);