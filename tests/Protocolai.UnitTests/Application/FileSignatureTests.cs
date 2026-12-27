using System.Text;
using Protocolai.Application.Files;

namespace Protocolai.UnitTests.Application;

public class FileSignatureTests
{
    [Theory]
    [InlineData("\u0089PNG\r\n\u001a\n0000", "image/png")]
    [InlineData("\u00ff\u00d8\u00ff\u00e0", "image/jpeg")]
    [InlineData("RIFF0000WEBP", "image/webp")]
    [InlineData("%PDF-1.7", "application/pdf")]
    [InlineData("ID3\u0004", "audio/mpeg")]
    [InlineData("\u00ff\u00fb\u0090", "audio/mpeg")]
    [InlineData("0000ftypM4A ", "audio/mp4")]
    [InlineData("OggS", "audio/ogg")]
    public async Task Known_signature_is_recognized_and_stream_rewound(string content, string expected)
    {
        using var stream = new MemoryStream(Encoding.Latin1.GetBytes(content + new string('0', 20)));

        var contentType = await FileSignature.DetectAsync(stream, TestContext.Current.CancellationToken);

        contentType.ShouldBe(expected);
        stream.Position.ShouldBe(0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("%PD")]
    [InlineData("RIFF0000WAVE")]
    [InlineData("0000ftypisom")]
    [InlineData("<html><body>")]
    [InlineData("MZ")]
    public async Task Unknown_or_truncated_signature_is_refused(string content)
    {
        using var stream = new MemoryStream(Encoding.Latin1.GetBytes(content));

        (await FileSignature.DetectAsync(stream, TestContext.Current.CancellationToken)).ShouldBeNull();
    }
}