namespace Protocolai.Domain.Complaints;

public sealed record ContactDetails(
    ContactChannel Channel, DateTimeOffset OccurredAt, string? ProtocolNumber, string? AttendantName, string? Notes);

/// <summary>Atendimento realizado com a empresa. Só é criado por <see cref="Complaint.AddContact"/>.</summary>
public sealed class Contact
{
    private Contact()
    {
    }

    internal Contact(Guid id, ContactDetails details)
    {
        Id = id;
        Channel = details.Channel;
        OccurredAt = details.OccurredAt;
        ProtocolNumber = details.ProtocolNumber;
        AttendantName = details.AttendantName;
        Notes = details.Notes;
    }

    public Guid Id { get; private set; }

    public Guid ComplaintId { get; private set; }

    public ContactChannel Channel { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string? ProtocolNumber { get; private set; }

    public string? AttendantName { get; private set; }

    public string? Notes { get; private set; }

    public DateTimeOffset? RecordingRequestedAt { get; private set; }

    internal void RequestRecording(DateTimeOffset requestedAt) => RecordingRequestedAt = requestedAt;
}