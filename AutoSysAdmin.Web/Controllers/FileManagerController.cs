using AutoSysAdmin.Application.Interfaces;
using AutoSysAdmin.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AutoSysAdmin.Web.Controllers
{
    public class FileManagerController : Controller
    {
        private readonly IFileManagerService _fileService;

        public FileManagerController(IFileManagerService fileService)
            => _fileService = fileService;

        // ── Browse ────────────────────────────────────────────────────

        public async Task<IActionResult> Index(string? path)
        {
            try
            {
                var items = await _fileService.GetContentsAsync(path);
                return View(BuildViewModel(path, items.ToList()));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // ── Upload ────────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(List<IFormFile> files, string? currentPath)
        {
            try
            {
                var valid = files.Where(f => f.Length > 0).ToList();
                foreach (var file in valid)
                    await _fileService.UploadFileAsync(currentPath, file.OpenReadStream(), file.FileName);

                TempData["Success"] = $"{valid.Count} file(s) uploaded successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Upload failed: {ex.Message}";
            }
            return RedirectToAction(nameof(Index), new { path = currentPath });
        }

        // ── Create Folder ─────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFolder(string folderName, string? currentPath)
        {
            try
            {
                await _fileService.CreateFolderAsync(currentPath, folderName);
                TempData["Success"] = $"Folder '{folderName}' created.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Create failed: {ex.Message}";
            }
            return RedirectToAction(nameof(Index), new { path = currentPath });
        }

        // ── Delete ────────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string itemPath, string? currentPath)
        {
            try
            {
                await _fileService.DeleteAsync(itemPath);
                TempData["Success"] = "Item deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Delete failed: {ex.Message}";
            }
            return RedirectToAction(nameof(Index), new { path = currentPath });
        }

        // ── Copy ──────────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Copy(string sourcePath, string destinationPath, string? currentPath)
        {
            try
            {
                await _fileService.CopyAsync(sourcePath, destinationPath);
                TempData["Success"] = "Item copied successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Copy failed: {ex.Message}";
            }
            return RedirectToAction(nameof(Index), new { path = currentPath });
        }

        // ── Move ──────────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Move(string sourcePath, string destinationPath, string? currentPath)
        {
            try
            {
                await _fileService.MoveAsync(sourcePath, destinationPath);
                TempData["Success"] = "Item moved successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Move failed: {ex.Message}";
            }
            return RedirectToAction(nameof(Index), new { path = currentPath });
        }

        // ── Download ──────────────────────────────────────────────────

        public async Task<IActionResult> Download(string itemPath)
        {
            try
            {
                var bytes = await _fileService.GetFileForDownloadAsync(itemPath);
                var fileName = _fileService.GetFileName(itemPath);
                return File(bytes, "application/octet-stream", fileName);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Download failed: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // ── Helpers ───────────────────────────────────────────────────

        private static FileManagerViewModel BuildViewModel(string? path, List<Application.DTOs.FileItemDto> items)
        {
            var current = path ?? string.Empty;
            var parts = current
                .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)
                .ToList();

            var parentPath = parts.Count > 0
                ? string.Join(Path.DirectorySeparatorChar, parts.Take(parts.Count - 1))
                : null;

            return new FileManagerViewModel
            {
                CurrentPath = current,
                ParentPath = parentPath,
                Items = items,
                BreadcrumbParts = parts
            };
        }
    }
}