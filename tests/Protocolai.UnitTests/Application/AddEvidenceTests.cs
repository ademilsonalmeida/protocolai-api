using Microsoft.Extensions.Time.Testing;
using Protocolai.Application.Abstractions;
using Protocolai.Application.Evidences;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;
using Protocolai.UnitTests.Domain;

namespace Protocolai.UnitTests.Application;

public class AddEvidenceTests
{
    private static readonly DateTimeOffset Now = ComplaintFactory.SaoPaulo(2026, 12, 24);

    private readonly Complaint _complaint = ComplaintFactory.Open(Now.AddDays(-1));
    private readonly InMemoryEvidenceStorage _storage = new();

    [Fact]
    public async Task Refused_save_leaves_no_file_behind()
    {
        var result = await UploadAsync(new ScriptedUnitOfWork(() => PersistenceErrors.ConcurrentUpdate));

        result.Error.ShouldBe(PersistenceErrors.ConcurrentUpdate);
        _storage.Contents.ShouldBeEmpty();
    }

    [Fact]
    public async Task Database_outage_leaves_no_file_behind()
    {
        var upload = () => UploadAsync(new ScriptedUnitOfWork(() => throw new TimeoutException("banco fora do ar")));

        await upload.ShouldThrowAsync<TimeoutException>();
        _storage.Contents.ShouldBeEmpty();
    }

    [Fact]
    public async Task Successful_save_keeps_the_file()
    {
        var result = await UploadAsync(new ScriptedUnitOfWork(Result.Success));

        _storage.Contents.ShouldHaveSingleItem().EvidenceId.ShouldBe(result.Value.Id);
    }

    [Theory]
    [InlineData("C:\\Users\\ana\\print.png", "print.png")]
    [InlineData("../../print.png", "print.png")]
    [InlineData("pri\r\nnt.png", "print.png")]
    [InlineData("pasta/", "arquivo")]
    public async Task File_name_keeps_only_its_printable_last_segment(string sent, string expected)
    {
        var result = await UploadAsync(new ScriptedUnitOfWork(Result.Success), sent);

        result.Value.FileName.ShouldBe(expected);
    }

    private Task<Result<Protocolai.Application.Complaints.EvidenceResponse>> UploadAsync(
        IUnitOfWork unitOfWork, string fileName = "print.png")
    {
        var useCase = new AddEvidence(
            new SingleComplaintRepository(_complaint), _storage, unitOfWork, new FakeTimeProvider(Now));
        var content = new MemoryStream([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0]);
        return useCase.ExecuteAsync(
            _complaint.OwnerId,
            _complaint.Id,
            new EvidenceUpload(fileName, content, null),
            TestContext.Current.CancellationToken);
    }

    private sealed class ScriptedUnitOfWork(Func<Result> save) : IUnitOfWork
    {
        public Task<Result> SaveChangesAsync(CancellationToken cancellationToken) => Task.FromResult(save());

        public void DiscardChanges()
        {
        }
    }

    private sealed class InMemoryEvidenceStorage : IEvidenceStorage
    {
        public List<EvidenceLocation> Contents { get; } = [];

        public Task<string> SaveAsync(EvidenceLocation location, Stream content, CancellationToken cancellationToken)
        {
            Contents.Add(location);
            return Task.FromResult(new string('a', 64));
        }

        public Stream? OpenRead(EvidenceLocation location) => null;

        public void Delete(EvidenceLocation location) => Contents.Remove(location);

        public void DeleteComplaint(Guid ownerId, Guid complaintId) => Contents.Clear();

        public void DeleteOwner(Guid ownerId) => Contents.Clear();
    }

    private sealed class SingleComplaintRepository(Complaint complaint) : IComplaintRepository
    {
        public Task<Complaint?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult(id == complaint.Id && ownerId == complaint.OwnerId ? complaint : null);

        public void Add(Complaint complaint) => throw new NotSupportedException();

        public void Remove(Complaint complaint) => throw new NotSupportedException();

        public Task<Page<Complaint>> ListAsync(
            Guid ownerId, ComplaintStatus? status, int page, int pageSize, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Complaint>> ListUnresolvedAsync(Guid ownerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}