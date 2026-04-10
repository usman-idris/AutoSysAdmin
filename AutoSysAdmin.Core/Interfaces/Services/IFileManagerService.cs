namespace AutoSysAdmin.Core.Interfaces.Services;

public interface IFileManagerService
{
    Task<IEnumerable<FileSystemInfo>> GetContentsAsync(string path);
    Task UploadFileAsync(string destinationPath, Stream fileStream, string fileName);
    Task DeleteAsync(string path);
    Task CopyAsync(string sourcePath, string destinationPath);
    Task MoveAsync(string sourcePath, string destinationPath);
    Task CreateFolderAsync(string path);
    Task<byte[]> GetFileForDownloadAsync(string path);
}
