using FixMyCampus.Application.Interfaces.Files;

namespace FixMyCampus.Application.Tests.Common;

public class FakeFileStorageService : IFileStorageService
{
    private readonly Dictionary<string, (byte[] Data, string ContentType)> _storage = new();

    public Task<string> SaveAsync(Stream fileStream, string fileName, string contentType, string destinationFolder, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        fileStream.CopyTo(ms);
        var key = $"{destinationFolder}/{fileName}".Replace('\\', '/');
        _storage[key] = (ms.ToArray(), contentType);
        return Task.FromResult(key);
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken ct)
    {
        if (!_storage.TryGetValue(storageKey, out var item))
            throw new FileNotFoundException($"File '{storageKey}' not found.");

        return Task.FromResult<Stream>(new MemoryStream(item.Data));
    }

    public Task DeleteAsync(string storageKey, CancellationToken ct)
    {
        _storage.Remove(storageKey);
        return Task.CompletedTask;
    }
}

