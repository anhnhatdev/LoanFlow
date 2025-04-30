using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Domain.Common;
using Microsoft.Extensions.Configuration;

namespace LoanFlow.Infrastructure.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly string _baseStoragePath;
    private readonly long _maxFileSize;
    private readonly HashSet<string> _allowedExtensions;

    public LocalFileStorageService(IConfiguration configuration)
    {
        _baseStoragePath = Path.Combine(AppContext.BaseDirectory, configuration["FileStorage:StoragePath"] ?? "uploads");
        _maxFileSize = long.TryParse(configuration["FileStorage:MaxFileSizeInBytes"], out var size) ? size : 5 * 1024 * 1024;
        
        var extensions = configuration.GetSection("FileStorage:AllowedExtensions").Get<string[]>() 
            ?? new[] { ".pdf", ".jpg", ".jpeg", ".png" };
        _allowedExtensions = new HashSet<string>(extensions, StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(_baseStoragePath))
        {
            Directory.CreateDirectory(_baseStoragePath);
        }
    }

    public async Task<Result<(string FilePath, string FileName, long FileSize)>> SaveFileAsync(
        Stream content,
        string originalFileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        if (content == null || content.Length == 0)
        {
            return Result<(string, string, long)>.Failure("Uploaded file is empty.", "EMPTY_FILE");
        }

        if (content.Length > _maxFileSize)
        {
            return Result<(string, string, long)>.Failure($"File exceeds maximum allowed size of {_maxFileSize / (1024 * 1024)}MB.", "FILE_TOO_LARGE");
        }

        var extension = Path.GetExtension(originalFileName);
        if (string.IsNullOrEmpty(extension) || !_allowedExtensions.Contains(extension))
        {
            return Result<(string, string, long)>.Failure(
                $"Invalid file format. Allowed extensions: {string.Join(", ", _allowedExtensions)}",
                "INVALID_FILE_TYPE");
        }

        var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
        var relativeFilePath = Path.Combine(DateTime.UtcNow.ToString("yyyy-MM"), uniqueFileName).Replace('\\', '/');
        var fullPath = Path.Combine(_baseStoragePath, relativeFilePath);

        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        content.Position = 0;
        await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true);
        await content.CopyToAsync(fileStream, cancellationToken);

        return Result<(string, string, long)>.Success((relativeFilePath, originalFileName, content.Length));
    }

    public Task<Stream?> GetFileStreamAsync(string relativeFilePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.Combine(_baseStoragePath, relativeFilePath);
        if (!File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task<bool> DeleteFileAsync(string relativeFilePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.Combine(_baseStoragePath, relativeFilePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }
}
