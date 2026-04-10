namespace AutoSysAdmin.Application.Interfaces
{
    public interface IEncryptionService
    {
        Task<string> EncryptFileAsync(string inputRelativePath, string password);
        Task<string> DecryptFileAsync(string inputRelativePath, string password);
        Task<string> ArchiveDirectoryAsync(string directoryRelativePath);
        Task<string> ExtractArchiveAsync(string archiveRelativePath, string destinationRelativePath);
    }
}