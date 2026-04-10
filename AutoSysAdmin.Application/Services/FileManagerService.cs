using AutoSysAdmin.Application.DTOs;
using AutoSysAdmin.Application.Interfaces;
using AutoSysAdmin.Core.Enums;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;

namespace AutoSysAdmin.Application.Services
{
    public class FileManagerService : IFileManagerService
    {
        private readonly string _rootPath;
        private readonly IOperationLogService _logService;

        public FileManagerService(
            IHostEnvironment env,
            IConfiguration config,
            IOperationLogService logService)
        {
            _logService = logService;

            var relativePath = config["FileStorage:RootPath"] ?? "wwwroot/uploads";

            // Support both absolute and wwwroot-relative paths
            _rootPath = Path.IsPathRooted(relativePath)
                ? relativePath
                : Path.Combine(env.ContentRootPath, relativePath);

            Directory.CreateDirectory(_rootPath);
        }

        // ── Path Helpers ──────────────────────────────────────────────

        private string Resolve(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return _rootPath;

            var full = Path.GetFullPath(Path.Combine(_rootPath, relativePath));

            if (!full.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Access denied: path traversal detected.");

            return full;
        }

        public string GetFileName(string relativePath)
            => Path.GetFileName(relativePath);

        private string ToRelative(string fullPath)
            => Path.GetRelativePath(_rootPath, fullPath);

        // ── Core Operations ───────────────────────────────────────────

        public async Task<IEnumerable<FileItemDto>> GetContentsAsync(string? relativePath)
        {
            var fullPath = Resolve(relativePath);
            var items = new List<FileItemDto>();

            // Directories first
            foreach (var dir in Directory.GetDirectories(fullPath).OrderBy(x => x))
            {
                var info = new DirectoryInfo(dir);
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
            var destFolder = Resolve(destinationRelativePath);
            var destFile = Path.Combine(destFolder, Path.GetFileName(fileName)); // sanitise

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
            var dest = Resolve(string.IsNullOrWhiteSpace(destinationRelativePath)
                ? ""
                : destinationRelativePath);

            if (File.Exists(source))
            {
                // If dest is a folder, place file inside it; otherwise treat dest as full target path
                var target = Directory.Exists(dest)
                    ? Path.Combine(dest, Path.GetFileName(source))
                    : dest;

                File.Copy(source, target, overwrite: true);
                await _logService.LogAsync(OperationType.FileCopy,
                    $"Copied: {Path.GetFileName(source)} → {destinationRelativePath}",
                    sourceRelativePath);
            }
            else if (Directory.Exists(source))
            {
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
            var dest = Resolve(string.IsNullOrWhiteSpace(destinationRelativePath)
                ? ""
                : destinationRelativePath);

            if (File.Exists(source))
            {
                var target = Directory.Exists(dest)
                    ? Path.Combine(dest, Path.GetFileName(source))
                    : dest;

                File.Move(source, target);
                await _logService.LogAsync(OperationType.FileMove,
                    $"Moved: {Path.GetFileName(source)} → {destinationRelativePath}",
                    sourceRelativePath);
            }
            else if (Directory.Exists(source))
            {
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
            var parent = Resolve(parentRelativePath);
            var newFolder = Path.Combine(parent, folderName);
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

        private static void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);

            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), overwrite: true);

            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(dest, Path.GetFileName(dir)));
        }
    }
}