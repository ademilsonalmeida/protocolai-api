using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace Protocolai.IntegrationTests.Support;

internal static class SampleFiles
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Conteúdo com assinatura PNG e corpo aleatório, único por chamada.</summary>
    public static byte[] Png(int size = 64) => [.. PngSignature, .. RandomNumberGenerator.GetBytes(size - PngSignature.Length)];

    public static MultipartFormDataContent Form(byte[] content, string fileName = "print.png", string? description = null)
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        var form = new MultipartFormDataContent { { file, "file", fileName } };
        if (description is not null)
        {
            form.Add(new StringContent(description), "description");
        }

        return form;
    }

    public static Task<HttpResponseMessage> UploadAsync(
        this HttpClient client, Guid complaintId, byte[] content, string fileName = "print.png", string? description = null) =>
        client.PostAsync(
            $"/api/v1/complaints/{complaintId}/evidences",
            Form(content, fileName, description),
            TestContext.Current.CancellationToken);
}