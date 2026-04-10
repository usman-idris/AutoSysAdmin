namespace AutoSysAdmin.Core.Interfaces.Services;

public interface IEncryptionService
{
    Task<string> EncryptFileAsync(string inputPath, string password);
    Task<string> DecryptFileAsync(string inputPath, string password);
    Task<string> ArchiveDirectoryAsync(string directoryPath);
    Task<string> ExtractArchiveAsync(string archivePath, string destinationPath);
}
