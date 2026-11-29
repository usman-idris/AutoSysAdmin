using AutoSysAdmin.Application.DTOs;
using AutoSysAdmin.Application.Interfaces;
using AutoSysAdmin.Core.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace AutoSysAdmin.Application.Services
{
    public class FileManagerService : IFileManagerService
    {
        private readonly ManagedFileStorage _storage;
        private readonly IOperationLogService _logService;

        public FileManagerService(
            IWebHostEnvironment env,
            IConfiguration config,
            IOperationLogService logService)
        {
            _logService = logService;

            _storage = new ManagedFileStorage(env, config);
        }

        private string Resolve(string? relativePath, bool allowRoot = false)
            => _storage.Resolve(relativePath, allowRoot);

        public string GetFileName(string relativePath)
            => Path.GetFileName(relativePath);

        private string ToRelative(string fullPath)
            => _storage.Relative(fullPath);

        // ── Core Operations ───────────────────────────────────────────

        public async Task<IEnumerable<FileItemDto>> GetContentsAsync(string? relativePath)
        {
            var fullPath = Resolve(relativePath, allowRoot: true);
            var items = new List<FileItemDto>();

            // Directories first
            foreach (var dir in Directory.GetDirectories(fullPath).OrderBy(x => x))
            {
                var info = new DirectoryInfo(dir);
                if ((info.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                items.Add(new FileItemDto
                {
                    Name = info.Name,
                    RelativePath = ToRelative(dir),
                    IsDirectory = true,
                    LastModified = info.LastWriteTime
                });
            }

            // Then files
            foreach (var file in Directory.GetFiles(fullPath).OrderBy(x => x))
            {
                var info = new FileInfo(file);
                if ((info.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                items.Add(new FileItemDto
                {
                    Name = info.Name,
                    RelativePath = ToRelative(file),
                    IsDirectory = false,
                    SizeBytes = info.Length,
                    LastModified = info.LastWriteTime,
                    Extension = info.Extension.TrimStart('.')
                });
            }

            return await Task.FromResult(items);
        }

        public async Task UploadFileAsync(string? destinationRelativePath, Stream fileStream, string fileName)
        {
            var destFolder = Resolve(destinationRelativePath, allowRoot: true);
            var destFile = _storage.Child(destFolder, Path.GetFileName(fileName));

            await using var fs = new FileStream(destFile, FileMode.Create);
            await fileStream.CopyToAsync(fs);

            await _logService.LogAsync(
                OperationType.FileUpload,
                $"Uploaded: {fileName}",
                ToRelative(destFile));
        }

        public async Task DeleteAsync(string relativePath)
        {
            var fullPath = Resolve(relativePath);

            if (Directory.Exists(fullPath))
            {
                ManagedFileStorage.CheckTree(fullPath);
                Directory.Delete(fullPath, recursive: true);
                await _logService.LogAsync(OperationType.FolderDelete,
                    $"Deleted folder: {Path.GetFileName(fullPath)}", relativePath);
            }
            else if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                await _logService.LogAsync(OperationType.FileDelete,
                    $"Deleted file: {Path.GetFileName(fullPath)}", relativePath);
            }
            else
            {
                throw new FileNotFoundException("Item not found.", relativePath);
            }
        }

        public async Task CopyAsync(string sourceRelativePath, string destinationRelativePath)
        {
            var source = Resolve(sourceRelativePath);
            var dest = Resolve(destinationRelativePath, allowRoot: true);

            if (File.Exists(source))
            {
                // If dest is a folder, place file inside it; otherwise treat dest as full target path
                var target = Directory.Exists(dest)
                    ? _storage.Child(dest, Path.GetFileName(source))
                    : dest;

                File.Copy(source, target, overwrite: true);
                await _logService.LogAsync(OperationType.FileCopy,
                    $"Copied: {Path.GetFileName(source)} → {destinationRelativePath}",
                    sourceRelativePath);
            }
            else if (Directory.Exists(source))
            {
                if (ManagedFileStorage.Contains(source, dest))
                    throw new IOException("Choose a destination outside the source folder.");

                ManagedFileStorage.CheckTree(source);
                CopyDirectory(source, dest);
                await _logService.LogAsync(OperationType.FileCopy,
                    $"Copied folder: {Path.GetFileName(source)} → {destinationRelativePath}",
                    sourceRelativePath);
            }
            else
            {
                throw new FileNotFoundException("Source not found.", sourceRelativePath);
            }
        }

        public async Task MoveAsync(string sourceRelativePath, string destinationRelativePath)
        {
            var source = Resolve(sourceRelativePath);
            var dest = Resolve(destinationRelativePath, allowRoot: true);

            if (File.Exists(source))
            {
                var target = Directory.Exists(dest)
                    ? _storage.Child(dest, Path.GetFileName(source))
                    : dest;

                File.Move(source, target);
                await _logService.LogAsync(OperationType.FileMove,
                    $"Moved: {Path.GetFileName(source)} → {destinationRelativePath}",
                    sourceRelativePath);
            }
            else if (Directory.Exists(source))
            {
                ManagedFileStorage.CheckTree(source);
                Directory.Move(source, dest);
                await _logService.LogAsync(OperationType.FileMove,
                    $"Moved folder: {Path.GetFileName(source)} → {destinationRelativePath}",
                    sourceRelativePath);
            }
            else
            {
                throw new FileNotFoundException("Source not found.", sourceRelativePath);
            }
        }

        public async Task CreateFolderAsync(string? parentRelativePath, string folderName)
        {
            var parent = Resolve(parentRelativePath, allowRoot: true);
            var newFolder = _storage.Child(parent, folderName);
            Directory.CreateDirectory(newFolder);

            await _logService.LogAsync(OperationType.FolderCreate,
                $"Created folder: {folderName}",
                ToRelative(newFolder));
        }

        public async Task<byte[]> GetFileForDownloadAsync(string relativePath)
        {
            var fullPath = Resolve(relativePath);

            if (!File.Exists(fullPath))
                throw new FileNotFoundException("File not found.", relativePath);

            var bytes = await File.ReadAllBytesAsync(fullPath);
            await _logService.LogAsync(OperationType.FileDownload,
                $"Downloaded: {Path.GetFileName(fullPath)}",
                relativePath);

            return bytes;
        }

        // ── Private Helpers ───────────────────────────────────────────

        private void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);

            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, _storage.Child(dest, Path.GetFileName(file)), overwrite: true);

            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, _storage.Child(dest, Path.GetFileName(dir)));
        }
    }
}