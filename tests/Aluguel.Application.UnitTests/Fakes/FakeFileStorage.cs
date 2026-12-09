using Aluguel.Application.Abstractions;

namespace Aluguel.Application.UnitTests.Fakes;

public sealed class FakeFileStorage : IFileStorage
{
    public Dictionary<string, byte[]> Arquivos { get; } = new(StringComparer.Ordinal);

    public Task<string> UploadAsync(string bucket, string path, Stream content, string contentType,
        CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        content.CopyTo(ms);
        Arquivos[$"{bucket}/{path}"] = ms.ToArray();
        return Task.FromResult(path);
    }

    public Task<Stream> DownloadAsync(string bucket, string path, CancellationToken ct = default)
    {
        if (!Arquivos.TryGetValue($"{bucket}/{path}", out var bytes))
            throw new FileNotFoundException(path);
        return Task.FromResult<Stream>(new MemoryStream(bytes));
    }

    public Task DeleteAsync(string bucket, string path, CancellationToken ct = default)
    {
        Arquivos.Remove($"{bucket}/{path}");
        return Task.CompletedTask;
    }
}
