using AutoSysAdmin.Application.DTOs;

namespace AutoSysAdmin.Application.Interfaces
{
    public interface IFileManagerService
    {
        Task<IEnumerable<FileItemDto>> GetContentsAsync(string? relativePath);
        Task UploadFileAsync(string? destinationRelativePath, Stream fileStream, string fileName);
        Task DeleteAsync(string relativePath);
        Task CopyAsync(string sourceRelativePath, string destinationRelativePath);
        Task MoveAsync(string sourceRelativePath, string destinationRelativePath);
        Task CreateFolderAsync(string? parentRelativePath, string folderName);
        Task<byte[]> GetFileForDownloadAsync(string relativePath);
        string GetFileName(string relativePath);
    }
}