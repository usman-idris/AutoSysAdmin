using AutoSysAdmin.Application.Interfaces;
using AutoSysAdmin.Core.Entities;
using AutoSysAdmin.Core.Enums;
using AutoSysAdmin.Infrastructure.UnitOfWork;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace AutoSysAdmin.Application.Services
{
    public class EncryptionService : IEncryptionService
    {
        private readonly ManagedFileStorage _storage;
        private readonly IUnitOfWork _uow;
        private readonly IOperationLogService _logService;

        // AES constants
        private const int KeySize = 256;       // bits
        private const int BlockSize = 128;     // bits
        private const int Iterations = 100_000;
        private const int SaltSize = 16;       // bytes
        private const int IvSize = 16;         // bytes

        public EncryptionService(
            IWebHostEnvironment env,
            IConfiguration config,
            IUnitOfWork uow,
            IOperationLogService logService)
        {
            _uow = uow;
            _logService = logService;

            _storage = new ManagedFileStorage(env, config);
        }

        private string Resolve(string? relativePath, bool allowRoot = false)
            => _storage.Resolve(relativePath, allowRoot);

        private string ToRelative(string fullPath)
            => _storage.Relative(fullPath);

        // ── Key Derivation ────────────────────────────────────────────

        private static (byte[] key, byte[] iv, byte[] salt) DeriveKeyAndIv(
            string password, byte[]? existingSalt = null)
        {
            var salt = existingSalt ?? RandomNumberGenerator.GetBytes(SaltSize);

            using var kdf = new Rfc2898DeriveBytes(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256);

            var key = kdf.GetBytes(KeySize / 8);
            var iv = kdf.GetBytes(IvSize);

            return (key, iv, salt);
        }

        // ── Encrypt ───────────────────────────────────────────────────

        public async Task<string> EncryptFileAsync(string inputRelativePath, string password)
        {
            var inputPath = Resolve(inputRelativePath);
            var fileName = Path.GetFileName(inputPath);
            var outputPath = _storage.Child(Path.GetDirectoryName(inputPath)!, fileName + ".enc");
            var outputRel = ToRelative(outputPath);

            try
            {
                if (!File.Exists(inputPath))
                    throw new FileNotFoundException("Source file not found.", inputRelativePath);

                var (key, iv, salt) = DeriveKeyAndIv(password);

                await using var inputStream = new FileStream(inputPath, FileMode.Open, FileAccess.Read);
                await using var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write);

                // File format: [MAGIC(4)] [SALT(16)] [IV(16)] [CIPHERTEXT...]
                var magic = Encoding.ASCII.GetBytes("ASAE"); // AutoSysAdmin Encrypted
                await outputStream.WriteAsync(magic);
                await outputStream.WriteAsync(salt);
                await outputStream.WriteAsync(iv);

                using var aes = Aes.Create();
                aes.KeySize = KeySize;
                aes.BlockSize = BlockSize;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = key;
                aes.IV = iv;

                await using var cryptoStream = new CryptoStream(
                    outputStream, aes.CreateEncryptor(), CryptoStreamMode.Write);

                await inputStream.CopyToAsync(cryptoStream);
                await cryptoStream.FlushFinalBlockAsync();

                var outputSize = new FileInfo(outputPath).Length;

                // Persist record
                await _uow.EncryptionRecords.AddAsync(new EncryptionRecord
                {
                    OriginalFileName = fileName,
                    OutputFileName = Path.GetFileName(outputPath),
                    OperationKind = "Encrypt",
                    FileSizeBytes = outputSize,
                    IsSuccess = true
                });
                await _uow.SaveChangesAsync();

                await _logService.LogAsync(
                    OperationType.Encrypt,
                    $"Encrypted: {fileName}",
                    outputRel);

                return outputRel;
            }
            catch (Exception ex)
            {
                if (File.Exists(outputPath)) File.Delete(outputPath);

                await _uow.EncryptionRecords.AddAsync(new EncryptionRecord
                {
                    OriginalFileName = fileName,
                    OutputFileName = string.Empty,
                    OperationKind = "Encrypt",
                    FileSizeBytes = 0,
                    IsSuccess = false,
                    ErrorMessage = ex.Message
                });
                await _uow.SaveChangesAsync();

                await _logService.LogAsync(
                    OperationType.Encrypt,
                    $"Encrypt failed: {fileName}",
                    inputRelativePath,
                    isSuccess: false,
                    errorMessage: ex.Message);

                throw;
            }
        }

        // ── Decrypt ───────────────────────────────────────────────────

        public async Task<string> DecryptFileAsync(string inputRelativePath, string password)
        {
            var inputPath = Resolve(inputRelativePath);
            var fileName = Path.GetFileName(inputPath);

            // Strip .enc to restore original name
            var outputName = fileName.EndsWith(".enc", StringComparison.OrdinalIgnoreCase)
                ? fileName[..^4]
                : fileName + ".decrypted";

            var outputPath = _storage.Child(Path.GetDirectoryName(inputPath)!, outputName);
            var outputRel = ToRelative(outputPath);

            try
            {
                if (!File.Exists(inputPath))
                    throw new FileNotFoundException("Encrypted file not found.", inputRelativePath);

                await using var inputStream = new FileStream(inputPath, FileMode.Open, FileAccess.Read);
                await using var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write);

                // Read and validate magic bytes
                var magic = new byte[4];
                await inputStream.ReadExactlyAsync(magic);
                if (Encoding.ASCII.GetString(magic) != "ASAE")
                    throw new InvalidDataException(
                        "This file was not encrypted by AutoSysAdmin or the file is corrupted.");

                // Read salt and derive key
                var salt = new byte[SaltSize];
                await inputStream.ReadExactlyAsync(salt);

                var (key, iv, _) = DeriveKeyAndIv(password, salt);

                // Read IV from file
                var storedIv = new byte[IvSize];
                await inputStream.ReadExactlyAsync(storedIv);

                using var aes = Aes.Create();
                aes.KeySize = KeySize;
                aes.BlockSize = BlockSize;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = key;
                aes.IV = storedIv;

                await using var cryptoStream = new CryptoStream(
                    inputStream, aes.CreateDecryptor(), CryptoStreamMode.Read);

                await cryptoStream.CopyToAsync(outputStream);

                var outputSize = new FileInfo(outputPath).Length;

                await _uow.EncryptionRecords.AddAsync(new EncryptionRecord
                {
                    OriginalFileName = fileName,
                    OutputFileName = outputName,
                    OperationKind = "Decrypt",
                    FileSizeBytes = outputSize,
                    IsSuccess = true
                });
                await _uow.SaveChangesAsync();

                await _logService.LogAsync(
                    OperationType.Decrypt,
                    $"Decrypted: {fileName}",
                    outputRel);

                return outputRel;
            }
            catch (Exception ex)
            {
                if (File.Exists(outputPath)) File.Delete(outputPath);

                await _uow.EncryptionRecords.AddAsync(new EncryptionRecord
                {
                    OriginalFileName = fileName,
                    OutputFileName = string.Empty,
                    OperationKind = "Decrypt",
                    FileSizeBytes = 0,
                    IsSuccess = false,
                    ErrorMessage = ex.Message
                });
                await _uow.SaveChangesAsync();

                await _logService.LogAsync(
                    OperationType.Decrypt,
                    $"Decrypt failed: {fileName}",
                    inputRelativePath,
                    isSuccess: false,
                    errorMessage: ex.Message);

                throw;
            }
        }

        // ── Archive (Zip) ─────────────────────────────────────────────

        public async Task<string> ArchiveDirectoryAsync(string directoryRelativePath)
        {
            var sourcePath = Resolve(directoryRelativePath);
            var dirName = Path.GetFileName(sourcePath.TrimEnd(Path.DirectorySeparatorChar));
            var outputPath = Resolve(ToRelative(sourcePath) + ".zip");
            var outputRel = ToRelative(outputPath);

            try
            {
                if (!Directory.Exists(sourcePath))
                    throw new DirectoryNotFoundException("Source directory not found.");

                ManagedFileStorage.CheckTree(sourcePath);

                if (File.Exists(outputPath))
                    File.Delete(outputPath);

                await Task.Run(() =>
                    ZipFile.CreateFromDirectory(sourcePath, outputPath,
                        CompressionLevel.Optimal, includeBaseDirectory: true));

                var outputSize = new FileInfo(outputPath).Length;

                await _uow.EncryptionRecords.AddAsync(new EncryptionRecord
                {
                    OriginalFileName = dirName,
                    OutputFileName = Path.GetFileName(outputPath),
                    OperationKind = "Archive",
                    FileSizeBytes = outputSize,
                    IsSuccess = true
                });
                await _uow.SaveChangesAsync();

                await _logService.LogAsync(
                    OperationType.Archive,
                    $"Archived folder: {dirName}",
                    outputRel);

                return outputRel;
            }
            catch (Exception ex)
            {
                if (File.Exists(outputPath)) File.Delete(outputPath);

                await _uow.EncryptionRecords.AddAsync(new EncryptionRecord
                {
                    OriginalFileName = dirName,
                    OutputFileName = string.Empty,
                    OperationKind = "Archive",
                    FileSizeBytes = 0,
                    IsSuccess = false,
                    ErrorMessage = ex.Message
                });
                await _uow.SaveChangesAsync();

                await _logService.LogAsync(
                    OperationType.Archive,
                    $"Archive failed: {dirName}",
                    directoryRelativePath,
                    isSuccess: false,
                    errorMessage: ex.Message);

                throw;
            }
        }

        // ── Extract (Unzip) ───────────────────────────────────────────

        public async Task<string> ExtractArchiveAsync(
            string archiveRelativePath, string destinationRelativePath)
        {
            var archivePath = Resolve(archiveRelativePath);
            var destPath = Resolve(destinationRelativePath, allowRoot: true);
            var fileName = Path.GetFileName(archivePath);

            try
            {
                if (!File.Exists(archivePath))
                    throw new FileNotFoundException("Archive not found.", archiveRelativePath);

                Directory.CreateDirectory(destPath);

                await Task.Run(() =>
                {
                    using var archive = ZipFile.OpenRead(archivePath);
                    foreach (var entry in archive.Entries)
                    {
                        if (Path.IsPathRooted(entry.FullName) || entry.FullName.Contains(':'))
                            throw new InvalidDataException("Archive entries must use relative file paths.");

                        var target = Resolve(Path.Combine(ToRelative(destPath), entry.FullName), allowRoot: true);
                        if (!ManagedFileStorage.Contains(destPath, target))
                            throw new InvalidDataException("Archive entries must stay within the destination directory.");
                    }

                    archive.ExtractToDirectory(destPath, overwriteFiles: true);
                });

                await _uow.EncryptionRecords.AddAsync(new EncryptionRecord
                {
                    OriginalFileName = fileName,
                    OutputFileName = Path.GetFileName(destPath),
                    OperationKind = "Extract",
                    FileSizeBytes = 0,
                    IsSuccess = true
                });
                await _uow.SaveChangesAsync();

                await _logService.LogAsync(
                    OperationType.Extract,
                    $"Extracted: {fileName} → {destinationRelativePath}",
                    destinationRelativePath);

                return destinationRelativePath;
            }
            catch (Exception ex)
            {
                await _uow.EncryptionRecords.AddAsync(new EncryptionRecord
                {
                    OriginalFileName = fileName,
                    OutputFileName = string.Empty,
                    OperationKind = "Extract",
                    FileSizeBytes = 0,
                    IsSuccess = false,
                    ErrorMessage = ex.Message
                });
                await _uow.SaveChangesAsync();

                await _logService.LogAsync(
                    OperationType.Extract,
                    $"Extract failed: {fileName}",
                    archiveRelativePath,
                    isSuccess: false,
                    errorMessage: ex.Message);

                throw;
            }
        }
    }
}