using LoanFlow.Domain.Common;

namespace LoanFlow.Application.Common.Interfaces;

public interface IFileStorageService
{
    Task<Result<(string FilePath, string FileName, long FileSize)>> SaveFileAsync(
        Stream content,
        string originalFileName,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<Stream?> GetFileStreamAsync(string relativeFilePath, CancellationToken cancellationToken = default);
    Task<bool> DeleteFileAsync(string relativeFilePath, CancellationToken cancellationToken = default);
}
