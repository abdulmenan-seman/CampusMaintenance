using FixMyCampus.Application.Interfaces.Files;

namespace FixMyCampus.Infrastructure.Services;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _rootPath = Path.Combine(AppContext.BaseDirectory, "uploads");

    public async Task<string> SaveAsync(Stream fileStream, string fileName, string contentType, string destinationFolder, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(fileStream);
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name is required.", nameof(fileName));

        if (string.IsNullOrWhiteSpace(destinationFolder))
            throw new ArgumentException("Destination folder is required.", nameof(destinationFolder));

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
        var extension = Path.GetExtension(fileName);
        if (!allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Unsupported file type.");

        var fileSizeLimitBytes = 10 * 1024 * 1024;
        if (fileStream.CanSeek && fileStream.Length > fileSizeLimitBytes)
            throw new InvalidOperationException("File exceeds the 10 MB size limit.");

        var targetDirectory = Path.Combine(_rootPath, destinationFolder.Trim().TrimStart('/', '\\'));
        Directory.CreateDirectory(targetDirectory);

        var safeFileName = Path.GetFileName(fileName);
        var storageKey = Path.Combine(destinationFolder.Trim().TrimStart('/', '\\'), safeFileName).Replace('\\', '/');
        var fullPath = Path.Combine(_rootPath, storageKey.Replace('/', Path.DirectorySeparatorChar));

        await using var output = File.Create(fullPath);
        fileStream.Position = 0;
        await fileStream.CopyToAsync(output, ct);

        return storageKey;
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new ArgumentException("Storage key is required.", nameof(storageKey));

        var fullPath = Path.Combine(_rootPath, storageKey.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("Attachment was not found.");

        return Task.FromResult<Stream>(File.OpenRead(fullPath));
    }

    public Task DeleteAsync(string storageKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            return Task.CompletedTask;

        var fullPath = Path.Combine(_rootPath, storageKey.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }
}
